using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Codebreaker
{
    [Serializable] public sealed class TrainingChapter
    {
        public string title;
        public double at;
    }
    [Serializable] public sealed class TrainingCaption
    {
        public string text;
        public string callout, voice;
        public float seconds;
        public double at;
    }
    [Serializable] public sealed class TrainingManifest
    {
        public TrainingChapter[] chapters = new TrainingChapter[0];
        public TrainingCaption[] captions = new TrainingCaption[0];
        public int framesPerSecond;
    }

    /// <summary>Local gameplay footage. Playback never executes commands in the player's operation.</summary>
    public sealed class TrainingFilm : IDisposable
    {
        public readonly RenderTexture Texture;
        public readonly TrainingManifest Manifest;
        private readonly GameObject host;
        private readonly VideoPlayer player;
        private readonly AudioSource narrator;
        private bool wantPlaying=true;
        private double requestedTime;
        private bool holdingForDialogue, seeking, revealAll, narrationStarted;
        private int dialogueIndex=-1, cachedWordCount=-1;
        private float dialogueAge;
        private float seekWarmup;
        private const float DialogueWordsPerSecond=3f;
        private string[] words=new string[0];
        private string cachedDialogue="";
        public string Error { get; private set; } = "";
        public bool Ready => player.isPrepared;
        public bool Playing => Ready && wantPlaying;
        public bool PlaybackRequested => wantPlaying;
        public bool Speaking => Playing && narrator.isPlaying;
        public bool Muted => narrator.mute;
        public bool HoldingForDialogue => holdingForDialogue;
        public int DialogueHolds { get; private set; }
        public float SpeechTime => narrator.clip==null?0:narrator.time;
        public float SpeechSeconds => narrator.clip==null?0:narrator.clip.length;
        public double FrameRate => player.frameRate;
        public long Frame => player.frame;
        public double Time => Ready ? player.time : requestedTime;
        public double Duration => Ready ? player.length : 0;
        public float Speed => player.playbackSpeed;
        public bool Ended => Ready && !wantPlaying && Duration>0 && Time>=Duration-.2;
        public int DialogueIndex => dialogueIndex;
        public int WordCount => words.Length;
        public int WordsShown => revealAll?words.Length:Math.Min(words.Length,Math.Max(1,1+(int)(dialogueAge*DialogueWordsPerSecond)));
        public bool FullyRevealed => WordsShown>=WordCount;
        private TrainingCaption Line => dialogueIndex>=0 && dialogueIndex<Manifest.captions.Length?Manifest.captions[dialogueIndex]:null;
        private float ReadingSeconds => Math.Max(5.5f,Math.Max(Line?.seconds??0,words.Length/DialogueWordsPerSecond)+1.25f);
        public string Callout => Line?.callout??"";
        public string Dialogue
        {
            get
            {
                int count=WordsShown;
                if(count!=cachedWordCount){cachedWordCount=count;cachedDialogue=string.Join(" ",words,0,count).ToUpperInvariant();}
                return cachedDialogue;
            }
        }
        public int Chapter
        {
            get
            {
                int found=0;
                double position=Line?.at??Time;
                for(int i=0;i<Manifest.chapters.Length;i++)if(position>=Manifest.chapters[i].at)found=i;
                return found;
            }
        }
        public string Caption
        {
            get
            {
                return Line?.text??"";
            }
        }
        public TrainingFilm(Transform parent)
        {
            const string basename="first-session";
            string directory=Path.Combine(Application.streamingAssetsPath,"Training");
            try
            {
                Manifest=JsonUtility.FromJson<TrainingManifest>(File.ReadAllText(Path.Combine(directory,basename+".json")))??new TrainingManifest();
            }
            catch(Exception ex) when(ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException)
            { Manifest=new TrainingManifest();Error="The training film is unavailable. Use F1 for the field manual."; }
            host=new GameObject("Training film / local playback");host.transform.SetParent(parent,false);
            narrator=host.AddComponent<AudioSource>();narrator.playOnAwake=false;narrator.spatialBlend=0;narrator.volume=.9f;
            Texture=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32){name="Training film",filterMode=FilterMode.Bilinear};
            Texture.Create();
            player=host.AddComponent<VideoPlayer>();
            player.playOnAwake=false;player.waitForFirstFrame=true;player.skipOnDrop=true;
            player.audioOutputMode=VideoAudioOutputMode.None;
            player.renderMode=VideoRenderMode.RenderTexture;player.targetTexture=Texture;
            player.source=VideoSource.Url;player.url=Path.Combine(directory,basename+".webm");
            player.errorReceived+=(_,message)=>{Error="Could not play the training film. Use F1 for the field manual.";wantPlaying=false;Debug.LogWarning("Training film: "+message);};
            player.prepareCompleted+=_=>
            {
                if(player.canSetPlaybackSpeed)player.playbackSpeed=.75f;
                if(requestedTime>0)player.time=requestedTime;
                BeginDialogue(LineAt(requestedTime));
                if(wantPlaying)player.Play();
            };
            player.seekCompleted+=_=>
            {seeking=false;seekWarmup=.15f;holdingForDialogue=false;if(wantPlaying)player.Play();};
            player.loopPointReached+=_=>{wantPlaying=false;narrator.Stop();};
            if(Error.Length==0 && File.Exists(player.url))player.Prepare();
            else Error="The training film is unavailable. Use F1 for the field manual.";
        }
        public void Toggle()
        {
            if(Error.Length>0)return;
            if(wantPlaying){Pause();return;}
            bool ended=Ended;wantPlaying=true;
            if(ended)Seek(0);
            if(Ready)
            {
                if(!holdingForDialogue)player.Play();
                if(narrationStarted)narrator.UnPause();else StartNarration();
            }
        }
        public void Pause(){wantPlaying=false;if(player!=null && player.isActiveAndEnabled)player.Pause();if(narrator!=null && narrator.isActiveAndEnabled)narrator.Pause();}
        public void Tick(float seconds)
        {
            if(!Ready || !wantPlaying || seeking || Error.Length>0)return;
            if(seekWarmup>0){seekWarmup=Math.Max(0,seekWarmup-seconds);return;}
            dialogueAge+=seconds;
            int next=dialogueIndex+1;
            double boundary=next<Manifest.captions.Length?Manifest.captions[next].at:Duration-.15;
            if(Time<boundary)
            {if(holdingForDialogue){holdingForDialogue=false;player.Play();}return;}
            if(dialogueAge<ReadingSeconds || narrator.isPlaying)
            {if(!holdingForDialogue)DialogueHolds++;holdingForDialogue=true;player.Pause();return;}
            holdingForDialogue=false;
            if(next<Manifest.captions.Length)BeginDialogue(next);
            player.Play();
        }
        private int LineAt(double time)
        {
            int index=0;
            for(int i=0;i<Manifest.captions.Length;i++)if(Manifest.captions[i].at<=time)index=i;else break;
            return index;
        }
        private void BeginDialogue(int index)
        {
            narrator.Stop();dialogueIndex=index;dialogueAge=0;cachedWordCount=-1;revealAll=false;narrationStarted=false;
            words=(Line?.text??"").Split(new[]{' ','\n'},StringSplitOptions.RemoveEmptyEntries);
            narrator.clip=string.IsNullOrEmpty(Line?.voice)?null:Resources.Load<AudioClip>(Line.voice);
            if(Ready && wantPlaying)StartNarration();
        }
        private void StartNarration()
        {
            if(narrator.clip!=null){narrator.pitch=1;narrator.Play();narrationStarted=true;}
        }
        public void ContinueDialogue()
        {
            if(!FullyRevealed){revealAll=true;return;}
            if(dialogueIndex+1<Manifest.captions.Length)
            {wantPlaying=true;Seek(Manifest.captions[dialogueIndex+1].at);}
        }
        public void ToggleVoice(){narrator.mute=!narrator.mute;}
        public void SetVolume(float volume){narrator.volume=volume;}
        public void Seek(double time)
        {
            requestedTime=Math.Max(0,Math.Min(time,Duration>0?Math.Max(0,Duration-.2):time));
            holdingForDialogue=false;
            seekWarmup=.15f;
            if(Ready)
            {
                if(Math.Abs(player.time-requestedTime)>.02){seeking=true;player.time=requestedTime;}
                BeginDialogue(LineAt(requestedTime));
                if(wantPlaying)player.Play();
            }
        }
        public void Replay(){wantPlaying=true;Seek(0);if(Ready)player.Play();}
        public void GoToChapter(int index)
        {
            if(Manifest.chapters.Length==0)return;
            index=Mathf.Clamp(index,0,Manifest.chapters.Length-1);
            wantPlaying=true;Seek(Manifest.chapters[index].at);if(Ready)player.Play();
        }
        public void ChangeSpeed(){if(player.canSetPlaybackSpeed)player.playbackSpeed=Speed<.9f?1:.75f;}
        public void Dispose()
        {
            if(player!=null && player.isActiveAndEnabled)player.Stop();
            if(narrator!=null && narrator.isActiveAndEnabled)narrator.Stop();
            if(host!=null)UnityEngine.Object.Destroy(host);
            if(Texture!=null){Texture.Release();UnityEngine.Object.Destroy(Texture);}
        }
    }

    public partial class CodebreakerGame
    {
        private DeskSession trainingOwner;
        private MissionSimulation trainingMission;
        private bool pausedBeforeTraining;
        private bool trainingExpanded;
        private static readonly Rect TrainingSeekBar=new Rect(58,746,1037,10);
        private bool WatchingTraining => trainingOwner!=null;

        private void UpdateTrainingFilm()
        {
            var visible=AtComputer && equipment!=null && equipment.Powered(ReceiverSeat?0:1) && CurrentDesk.BootUntil==0 && CurrentDesk.Desktop.App==DesktopApp.Training?CurrentDesk:null;
            if(visible==trainingOwner)
            {
                if(visible!=null){visible.Training?.SetVolume(muted?0:.9f);visible.Training?.Tick(Time.unscaledDeltaTime);}
                return;
            }
            EndTrainingFilm();
            if(visible==null)return;
            trainingOwner=visible;trainingMission=Mission;pausedBeforeTraining=Mission.Paused;Mission.Paused=true;
            if(visible.Training==null)visible.Training=new TrainingFilm(transform);
        }
        private void EndTrainingFilm()
        {
            if(trainingOwner==null)return;
            trainingOwner.Training?.Pause();
            if(trainingMission==Mission)Mission.Paused=pausedBeforeTraining;
            trainingOwner=null;trainingMission=null;
            trainingExpanded=false;
            trainingChapters=false;
        }
        private void DisposeTrainingFilms()
        {
            EndTrainingFilm();
            receiverDesk?.Training?.Dispose();transmitterDesk?.Training?.Dispose();
            if(receiverDesk!=null)receiverDesk.Training=null;
            if(transmitterDesk!=null)transmitterDesk.Training=null;
        }
        private Texture2D commanderPortrait;
        private Font briefingFont;
        private bool trainingChapters;
        private static readonly Color BriefingBlack=FieldUI.Hex("080C0A"),BriefingGold=FieldUI.Hex("EAC57D"),BriefingRed=FieldUI.Hex("EF684B");
        private void EnsureBriefingArt()
        {
            if(briefingFont==null)briefingFont=Resources.Load<Font>("Fonts/Briefing")??ui.Sans;
            if(commanderPortrait==null)
            {commanderPortrait=Resources.Load<Texture2D>("Training/Commander");if(commanderPortrait!=null)commanderPortrait.filterMode=FilterMode.Point;}
        }
        private static Rect PortraitFrame(TrainingFilm film)=>new Rect(film!=null&&film.Speaking&&(int)(UnityEngine.Time.realtimeSinceStartup*8)%2==0?.5f:0,0,.5f,1);
        private string FilmChapter(TrainingFilm film)=>film!=null && film.Manifest.chapters.Length>0?film.Manifest.chapters[film.Chapter].title.ToUpperInvariant():"YOUR FIRST DISPATCH";
        private void BriefingText(BookPrintCanvas canvas,Rect rect,string text,int size,Color color)
        {if(PrintingDesktop)canvas.Text(rect,text,size,color,briefingFont,true,TextAnchor.UpperLeft);}
        private void DrawTrainingFilm(BookPrintCanvas canvas,DeskSession desk)
        {
            EnsureBriefingArt();var film=desk.Training;
            DesktopButton(canvas,desk,new Rect(1305,37,170,44),"Expand","TrainingExpand",film!=null && film.Ready);
            DesktopFill(canvas,new Rect(54,104,1490,702),BriefingBlack);
            if(film!=null && film.Ready && PrintingDesktop)canvas.Image(new Rect(162,104,800,450),film.Texture,null,film.Frame);
            else BriefingText(canvas,new Rect(110,275,850,120),film?.Error.Length>0?film.Error:"PREPARING YOUR BRIEFING...",28,Color.white);
            BriefingText(canvas,new Rect(1090,117,420,76),"AES-CBC / "+FilmChapter(film),25,BriefingGold);
            DesktopFill(canvas,new Rect(54,554,1490,4),BriefingRed);
            BriefingText(canvas,new Rect(80,570,1050,34),"CAPTAIN WARD / SIGNALS CORPS",22,BriefingGold);
            string dialogue=film==null?"":film.Error.Length>0?film.Error.ToUpperInvariant():film.Ended?"GOOD WORK, OPERATOR. REPLAY THE FILM, OR RETURN TO YOUR OWN OPERATION.":film.Dialogue;
            BriefingText(canvas,new Rect(80,612,1035,100),dialogue,28,Color.white);
            DesktopText(canvas,new Rect(80,714,1035,34),film?.Callout??"",22,BriefingGold,true);
            if(commanderPortrait!=null && PrintingDesktop)canvas.Image(new Rect(1130,222,410,410),commanderPortrait,PortraitFrame(film));
            BriefingText(canvas,new Rect(1145,648,380,50),film==null?"":!film.Playing?"BRIEFING PAUSED":film.HoldingForDialogue?"TAKE YOUR TIME, OPERATOR.":"WATCH THE DEMONSTRATION.",16,BriefingGold);
            DesktopButton(canvas,desk,new Rect(1146,708,380,44),"Choose chapter","TrainingChapters",film!=null);
            DesktopFill(canvas,TrainingSeekBar,DesktopDark);
            if(film!=null && film.Duration>0)DesktopFill(canvas,new Rect(TrainingSeekBar.x,TrainingSeekBar.y,TrainingSeekBar.width*(float)(film.Time/film.Duration),TrainingSeekBar.height),BriefingGold);
            desk.Controls.Add(new DesktopControl{Rect=new Rect(58,740,1037,20),Action="TrainingSeek",Enabled=film!=null && film.Ready});
            bool available=film!=null && film.Error.Length==0;
            DesktopButton(canvas,desk,new Rect(58,762,125,44),film!=null&&film.Playing?"Pause":"Play","TrainingPlay",available);
            DesktopButton(canvas,desk,new Rect(195,762,125,44),"Replay","TrainingReplay",available);
            DesktopButton(canvas,desk,new Rect(332,762,125,44),"Previous","TrainingPrevious",available);
            DesktopButton(canvas,desk,new Rect(469,762,110,44),"Next","TrainingNext",available);
            DesktopButton(canvas,desk,new Rect(591,762,250,44),film!=null&&film.FullyRevealed?"Next line / Enter":"Show full line","TrainingContinue",available);
            DesktopButton(canvas,desk,new Rect(853,762,120,44),film!=null&&film.Muted?"Voice off":"Voice on","TrainingVoice",available);
            DesktopButton(canvas,desk,new Rect(985,762,110,44),film!=null&&film.Speed<.9f?"Slow":"Normal","TrainingSpeed",available);
            if(trainingChapters && film!=null)
            {
                DesktopBevel(canvas,new Rect(1090,104,446,70+film.Manifest.chapters.Length*45));
                DesktopText(canvas,new Rect(1105,116,415,40),"CHOOSE A CHAPTER",26,DesktopBlue);
                for(int i=0;i<film.Manifest.chapters.Length;i++)
                    DesktopButton(canvas,desk,new Rect(1100,166+i*45,428,44),(i+1)+". "+film.Manifest.chapters[i].title,"TrainingChapter:"+i,available);
            }
        }
        private static string FilmTime(double seconds)=>TimeSpan.FromSeconds(Math.Max(0,seconds)).ToString(@"mm\:ss");
        private bool UseTrainingControl(DeskSession desk,string action)
        {
            if(!action.StartsWith("Training",StringComparison.Ordinal))return false;
            var film=desk.Training;if(film==null)return true;
            if(action=="TrainingPlay")film.Toggle();
            else if(action=="TrainingExpand")trainingExpanded=true;
            else if(action=="TrainingChapters")trainingChapters=!trainingChapters;
            else if(action=="TrainingContinue")film.ContinueDialogue();
            else if(action=="TrainingVoice")film.ToggleVoice();
            else if(action=="TrainingReplay")film.Replay();
            else if(action=="TrainingPrevious")film.GoToChapter(film.Chapter-1);
            else if(action=="TrainingNext")film.GoToChapter(film.Chapter+1);
            else if(action=="TrainingSpeed")film.ChangeSpeed();
            else if(action.StartsWith("TrainingChapter:")&&int.TryParse(action.Substring(16),out int chapter))
            {film.GoToChapter(chapter);trainingChapters=false;}
            return true;
        }
        private bool HandleTrainingKeys(Event e)
        {
            if(!AtComputer || CurrentDesk.Desktop.App!=DesktopApp.Training)return false;
            var film=CurrentDesk.Training;
            if(film!=null)
            {
                if(e.keyCode==KeyCode.Space)film.Toggle();
                else if(e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter)film.ContinueDialogue();
                else if(e.keyCode==KeyCode.M)film.ToggleVoice();
                else if(e.keyCode==KeyCode.F1)SetRoomFocus(RoomFocus.Manual);
                else if(e.keyCode==KeyCode.F)trainingExpanded=!trainingExpanded;
                else if(e.keyCode==KeyCode.LeftArrow)film.Seek(film.Time-5);
                else if(e.keyCode==KeyCode.RightArrow)film.Seek(film.Time+5);
                else if(e.keyCode==KeyCode.Home)film.Replay();
            }
            e.Use();return true;
        }
        private void DrawExpandedTrainingFilm()
        {
            EnsureBriefingArt();var film=trainingOwner.Training;
            FieldUI.Fill(new Rect(0,0,1600,900),BriefingBlack);
            ui.Text(new Rect(80,19,645,44),"AES-CBC / "+FilmChapter(film),23,Color.white,briefingFont);
            if(ui.Button(new Rect(1020,20,170,38),"Chapters"))trainingChapters=!trainingChapters;
            if(ui.Button(new Rect(1210,20,310,38),"Return to computer"))trainingExpanded=false;
            if(film.Ready)GUI.DrawTexture(new Rect(80,74,1360,530),film.Texture,ScaleMode.ScaleToFit,false);
            FieldUI.Fill(new Rect(0,610,1600,290),BriefingBlack);
            FieldUI.Fill(new Rect(0,610,1600,4),BriefingRed);
            ui.Text(new Rect(80,630,1035,38),"CAPTAIN WARD / SIGNALS CORPS",23,BriefingGold,briefingFont);
            string dialogue=film.Error.Length>0?film.Error.ToUpperInvariant():film.Ended?"GOOD WORK, OPERATOR. REPLAY THE FILM, OR RETURN TO YOUR OWN OPERATION.":film.Dialogue;
            ui.Text(new Rect(80,678,1040,125),dialogue,31,Color.white,briefingFont,true);
            ui.Text(new Rect(80,804,1040,36),film.Callout,24,BriefingGold,ui.Mono);
            var seek=new Rect(80,844,1040,6);
            FieldUI.Fill(seek,FieldUI.Line);
            if(film.Duration>0)FieldUI.Fill(new Rect(seek.x,seek.y,seek.width*(float)(film.Time/film.Duration),seek.height),BriefingGold);
            if(Event.current.type==EventType.MouseDown && Event.current.button==0 && new Rect(80,838,1040,18).Contains(Event.current.mousePosition))
            {film.Seek(Mathf.InverseLerp(seek.x,seek.xMax,Event.current.mousePosition.x)*film.Duration);Event.current.Use();}
            if(ui.Button(new Rect(80,858,112,32),film.Playing?"Pause":"Play"))film.Toggle();
            if(ui.Button(new Rect(204,858,112,32),"Replay"))film.Replay();
            if(ui.Button(new Rect(328,858,112,32),"Previous"))film.GoToChapter(film.Chapter-1);
            if(ui.Button(new Rect(452,858,112,32),"Next"))film.GoToChapter(film.Chapter+1);
            if(ui.Button(new Rect(576,858,264,32),film.FullyRevealed?"Next line / Enter":"Show full line / Enter"))film.ContinueDialogue();
            if(ui.Button(new Rect(852,858,128,32),film.Muted?"Voice off / M":"Voice on / M"))film.ToggleVoice();
            if(ui.Button(new Rect(992,858,128,32),film.Speed<.9f?"Slow pace":"Normal pace"))film.ChangeSpeed();
            if(commanderPortrait!=null)GUI.DrawTextureWithTexCoords(new Rect(1180,480,420,420),commanderPortrait,PortraitFrame(film),true);
            if(trainingChapters)
            {
                FieldUI.Fill(new Rect(1090,76,446,24+film.Manifest.chapters.Length*49),FieldUI.Panel);
                for(int i=0;i<film.Manifest.chapters.Length;i++)
                    if(ui.Button(new Rect(1102,88+i*49,422,43),(i+1)+". "+film.Manifest.chapters[i].title))
                    {film.GoToChapter(i);trainingChapters=false;}
            }
        }
    }
}
