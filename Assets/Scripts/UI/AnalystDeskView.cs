using System;
using System.Linq;
using System.IO;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private bool analystDesk=true,blankAnalysis,eraser,markingPaper;
        private bool analystGuide=true;
        private static readonly Rect AnalystPaper = new Rect(69,145,949,642);
        private static readonly Rect AnalystNotes = new Rect(1045,373,475,414);
        private static readonly Rect PencilArea = new Rect(1072,557,420,181);
        private static readonly Rect BlankPencilArea = new Rect(110,252,866,470);
        private static readonly Vector2 PaperWheelCenter = new Vector2(268,455);
        private float paperWheelAngle,paperWheelRotation;
        private PaperDrawing ActiveDrawing => blankAnalysis?PaperDraft.blankDrawing:PaperDraft.drawing;

        private bool DeskPaperButton(Rect rect,string text,bool active=false)
        {
            bool hover=rect.Contains(Event.current.mousePosition);
            FieldUI.Fill(rect,active?FieldUI.Hex("D4C6A7"):hover?FieldUI.Hex("E5D9BE"):FieldUI.Hex("EEE5D1"));
            FieldUI.Border(rect,FieldUI.Hex("B9A98B"));
            ui.Text(rect,text,15,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        private void DeskSheet(Rect rect,Color color)
        {
            FieldUI.Fill(new Rect(rect.x+5,rect.y+6,rect.width,rect.height),new Color(0,0,0,.28f));
            FieldUI.Fill(new Rect(rect.x-2,rect.y+3,rect.width,rect.height),FieldUI.Hex("C9BEA5"));
            FieldUI.Fill(rect,color);
            for(int i=0;i<20;i++)
                FieldUI.Fill(new Rect(rect.x+4,rect.y+8+i*31,rect.width-8,.5f),new Color(.35f,.29f,.16f,.025f));
        }
        private void DrawAnalystDesk()
        {
            var packet=NotebookPacket;
            if(packet==null && Mission.Captured.Any(p=>p.SessionNumber==Mission.SessionNumber))
            { notebookPacket=Mission.Captured.First(p=>p.SessionNumber==Mission.SessionNumber).Id;packet=NotebookPacket; }
            FieldUI.Fill(new Rect(0,0,1600,900),FieldUI.Hex("3B3027"));
            for(int i=0;i<8;i++)
            {
                FieldUI.Fill(new Rect(0,138+i*97,1600,2),new Color(.08f,.05f,.025f,.3f));
                FieldUI.Fill(new Rect(0,141+i*97,1600,1),new Color(.75f,.57f,.32f,.07f));
            }
            ui.Text(new Rect(70,25,700,44),"The analyst’s desk",34,FieldUI.Hex("E8DDC3"),ui.Serif);
            ui.Text(new Rect(70,76,925,31),"1  CHOOSE A METHOD    2  TRY A READING    3  CHECK YOUR WORK",15,FieldUI.Hex("B7A78C"),ui.Mono);
            ui.Text(new Rect(1050,28,470,27),"MISSION "+Mission.SessionNumber+"  /  "+(Mission.Paused?"PAUSED":Mission.Remaining+" LEFT"),21,FieldUI.Paper,ui.Mono,false,TextAnchor.UpperRight);
            ui.Text(new Rect(1050,65,470,24),Mission.Listening?"RECORDER LIVE · TIME CONTINUES":"12 CITIES / 4 STRONGHOLDS",14,FieldUI.Hex("BCBD9F"),ui.Mono,false,TextAnchor.UpperRight);
            if(DeskPaperButton(new Rect(70,110,180,27),"Reference folder"))
            { analystDesk=false;notebookMethod=0;paperField="";markingPaper=false;NotebookRustle(); }
            if(DeskPaperButton(new Rect(264,110,160,27),blankAnalysis?"Cipher sheet":"Blank sheet",blankAnalysis))
            { blankAnalysis=!blankAnalysis;paperField="";markingPaper=false;if(blankAnalysis)analystGuide=false; }
            if(DeskPaperButton(new Rect(438,110,199,27),"How to analyse",analystGuide))
            {analystGuide=true;paperField="";markingPaper=false;}
            if(DeskPaperButton(new Rect(651,110,267,27),"All ten analysis instruments"))SetRoomFocus(RoomFocus.Cipher);
            if(DeskPaperButton(new Rect(1235,110,135,27),"‹ Intercept")){ChangeNotebookPacket(-1);markingPaper=false;}
            if(DeskPaperButton(new Rect(1382,110,138,27),"Intercept ›")){ChangeNotebookPacket(1);markingPaper=false;}
            packet=NotebookPacket;
            DeskSheet(AnalystPaper,FieldUI.Hex("F1E9D5"));
            DeskSheet(new Rect(1045,145,475,224),FieldUI.Hex("E8DFC8"));
            DeskSheet(AnalystNotes,FieldUI.Hex("F5EDD9"));
            // A steel clip and pencil rest on the actual writing surface.
            FieldUI.Border(new Rect(82,157,12,49),FieldUI.Hex("8F928C"),2);
            FieldUI.Border(new Rect(86,161,11,39),FieldUI.Hex("B2B0A3"),1);
            FieldUI.Wire(new Vector2(733,817),new Vector2(1031,810),FieldUI.Hex("B78A3D"),9);
            FieldUI.Wire(new Vector2(733,815),new Vector2(1031,808),FieldUI.Hex("E0B45D"),2);
            FieldUI.Wire(new Vector2(716,818),new Vector2(737,817),FieldUI.Hex("CBB28C"),7);
            FieldUI.Wire(new Vector2(714,818),new Vector2(722,818),PencilBlue,3);
            if(packet==null)
            {
                ui.Text(new Rect(110,175,850,42),"A fresh sheet",29,NotebookInk,ui.Serif);
                ui.Text(new Rect(110,260,810,160),"Capture an inner-cipher message on T-02 to pin it here.\n\nUse the reference folder for worked examples while you prepare the receiver.",25,NotebookInk,ui.Serif,true);
                ui.Text(new Rect(1072,171,414,90),"OBSERVATIONS\nNo intercept pinned yet.",18,PencilBlue,ui.Mono,true);
                return;
            }
            var worksheet=notebook.Worksheet(packet.Id);
            var draft=worksheet.Current;
            ui.Text(new Rect(110,163,530,29),packet.FileName+" / MISSION "+packet.SessionNumber,19,NotebookInk,ui.Mono);
            ui.Text(new Rect(110,194,530,21),packet.Sender+" → "+packet.Recipient+"  /  "+packet.Channel,13,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(632,166,35,29),"‹"))ChangePaperDraft(worksheet,-1);
            ui.Text(new Rect(674,173,125,23),"DRAFT "+(worksheet.active+1)+" / "+worksheet.attempts.Count,13,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(799,166,35,29),"›"))ChangePaperDraft(worksheet,1);
            if(DeskPaperButton(new Rect(845,166,130,29),"Copy draft") && worksheet.attempts.Count<12)
            {worksheet.NewDraft();DirtyNotebook();paperField="";markingPaper=false;}
            draft=worksheet.Current;
            if(blankAnalysis)
            {
                ui.Text(new Rect(110,222,850,25),"SCRATCH PAPER / DRAG TO WRITE, CIRCLE, OR CROSS OUT",16,PencilBlue,ui.Mono);
                DrawPencilSheet(BlankPencilArea,draft.blankDrawing);
                ui.Text(new Rect(110,747,860,22),"Your marks stay with this intercept and draft.",14,PencilBlue,ui.Mono);
            }
            else DrawAnalystCipherSheet(packet,draft);
            draft=worksheet.Current;
            DrawAnalystObservations(packet,draft);
            if(DeskPaperButton(new Rect(1072,388,204,29),"Method guide",analystGuide)){analystGuide=true;paperField="";markingPaper=false;}
            if(DeskPaperButton(new Rect(1288,388,204,29),"Pencil notes",!analystGuide))analystGuide=false;
            if(analystGuide)DrawAnalystGuide(draft);
            else
            {
                if(DeskPaperButton(new Rect(1072,429,121,30),"Pencil",!eraser)){eraser=false;paperField="";}
                if(DeskPaperButton(new Rect(1203,429,121,30),"Eraser",eraser)){eraser=true;paperField="";}
                if(DeskPaperButton(new Rect(1334,429,158,30),"Undo mark")){ActiveDrawing.Undo();DirtyNotebook();}
                DrawDeskWriting(new Rect(1072,474,420,67),"notes",draft.notes,"Click to write your reasoning…",17);
                if(!blankAnalysis)DrawPencilSheet(PencilArea,draft.drawing);
                ui.Text(new Rect(1072,751,420,24),notebookDirty?"Filing pencil notes…":"Pencil notes filed with this intercept.",13,PencilBlue,ui.Mono);
            }
            ui.Text(new Rect(70,843,1450,30),"Click beneath a cipher letter and type a guess. Drag on scratch paper to draw. F2 opens this desk from a computer. Esc returns to the room.",15,FieldUI.Hex("D3C5A9"),ui.Serif);
            if(paperNotice.Length>0)ui.Text(new Rect(70,880,1450,20),paperNotice,13,FieldUI.Paper,ui.Mono);
        }
        private void DrawAnalystCipherSheet(Transmission packet,PaperAttempt draft)
        {
            string[] scopes={"Pencil","One shift","Repeating","Substitution","Columns"};
            for(int i=0;i<scopes.Length;i++)
                if(DeskPaperButton(new Rect(110+i*174,223,164,29),scopes[i],(int)draft.method==i) && (int)draft.method!=i)
                {
                    var sheet=notebook.Worksheet(packet.Id);
                    if(sheet.attempts.Count>=12){paperNotice="Keep at most twelve drafts per intercept.";continue;}
                    sheet.NewDraft();draft=sheet.Current;draft.method=(PaperMethod)i;
                    draft.guesses=draft.transcription=draft.key="";draft.page=0;paperField="";DirtyNotebook();
                }
            ui.Text(new Rect(111,264,860,66),packet.Ciphertext,17,NotebookInk,ui.Mono,true);
            bool shift=draft.method==PaperMethod.Shift;
            int columns=shift?24:40,pageSize=ActivePaperPageSize;
            float sheetX=shift?455:110;
            if(shift)DrawPaperShiftWheel(packet,draft);
            ui.Text(new Rect(sheetX,339,975-sheetX,22),shift?"CIPHER / YOUR PENCIL READING":
                "CIPHER / YOUR PENCIL READING     (digits remain in the slip above)",13,PencilBlue,ui.Mono);
            string symbols=draft.Symbols(packet.Ciphertext),guesses=draft.Guesses(packet.Ciphertext);
            int pages=Math.Max(1,(symbols.Length+pageSize-1)/pageSize);
            draft.page=Mathf.Clamp(draft.page,0,pages-1);
            int start=draft.page*pageSize;
            int[] matches=draft.Matches(packet.Ciphertext);
            int matchLength=draft.Symbols(draft.pattern).Length;
            for(int i=0;i<pageSize && i+start<symbols.Length;i++)
            {
                int at=i+start;float x=sheetX+3+i%columns*21.4f,y=371+i/columns*56;
                var printed=new Rect(x,y,21,22);var guess=new Rect(x,y+23,21,27);
                if(matches.Any(n=>at>=n && at<n+matchLength))FieldUI.Fill(printed,FieldUI.Hex("E8CF8E"));
                if(paperField=="guess" && paperCursor==at)FieldUI.Fill(guess,FieldUI.Hex("D4DCCB"));
                ui.Text(printed,symbols[at].ToString(),17,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
                ui.Text(guess,guesses[at]=='_'?"":guesses[at].ToString(),19,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
                FieldUI.Wire(new Vector2(x+1,y+49),new Vector2(x+19,y+49),FieldUI.Hex("BAAD92"),.8f);
                if(GUI.Button(printed,GUIContent.none,GUIStyle.none)){draft.pattern=symbols[at].ToString();DirtyNotebook();}
                if(GUI.Button(guess,GUIContent.none,GUIStyle.none)){paperField="guess";paperCursor=at;paperSelectAll=false;}
            }
            if(DeskPaperButton(new Rect(sheetX,544,34,26),"‹")){draft.page=Math.Max(0,draft.page-1);paperField="";}
            ui.Text(new Rect(sheetX+43,548,257,22),"SYMBOLS "+(start+1)+"–"+Math.Min(start+pageSize,symbols.Length)+" / "+symbols.Length,13,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(sheetX+305,544,34,26),"›")){draft.page=Math.Min(pages-1,draft.page+1);paperField="";}
            if(draft.method==PaperMethod.Vigenere || draft.method==PaperMethod.Columns)
            {
                ui.Text(new Rect(499,548,260,22),"TRIAL PERIOD / "+draft.width,13,PencilBlue,ui.Mono);
                if(DeskPaperButton(new Rect(750,544,34,26),"−"))ChangePaperWidth(draft,-1);
                if(DeskPaperButton(new Rect(795,544,34,26),"+"))ChangePaperWidth(draft,1);
            }
            ui.Text(new Rect(110,585,859,24),"FULL TRANSCRIPTION / TYPE HERE OR COMPLETE THE PENCIL BLANKS",14,PencilBlue,ui.Mono);
            DrawDeskWriting(new Rect(110,615,863,73),"transcription",draft.transcription,"Write a complete reading, including its numbers…",19);
            string reading=draft.Reading(packet.Ciphertext);
            var check=PaperReadingStatus(packet,reading);
            ui.Text(new Rect(110,697,860,24),check?.Message??"Test one hypothesis at a time. A script run takes 30 seconds.",13,check==null?PencilBlue:VerdictColor(check),ui.Mono);
            if(DeskPaperButton(new Rect(110,736,227,30),"Open Python Editor"))OpenPaperScript(packet);
            if(DeskPaperButton(new Rect(349,736,239,30),"Check my reading"))CheckPlayerReading(packet,reading);
            bool wasEnabled=GUI.enabled;GUI.enabled=wasEnabled && check!=null && check.Correct && check.IsOrder;
            if(DeskPaperButton(new Rect(600,736,373,30),"Use checked reading in dispatch"))
            {
                try {File.WriteAllText(Path.Combine(Terminal.Workspace,"notes","decrypted.txt"),reading);SetRoomFocus(RoomFocus.Report);}
                catch(IOException ex){paperNotice="Could not attach the reading: "+ex.Message;}
            }
            GUI.enabled=wasEnabled;
        }
        private void SetPaperShift(Transmission packet,PaperAttempt draft,int shift)
        {
            draft.SetShift(packet.Ciphertext,shift);
            paperField="shift-wheel";paperSelectAll=false;paperVerification=null;
            GUI.FocusControl(null);DirtyNotebook();
        }
        private void DrawPaperShiftWheel(Transmission packet,PaperAttempt draft)
        {
            var center=PaperWheelCenter;
            int? trial=draft.TrialShift(packet.Ciphertext);
            int shift=trial??0;
            var e=Event.current;
            int control=GUIUtility.GetControlID("paper-shift-wheel".GetHashCode(),FocusType.Passive);
            Vector2 pointer=e.mousePosition-center;
            float angle=Mathf.Atan2(pointer.x,-pointer.y)*Mathf.Rad2Deg;
            if(e.type==EventType.MouseDown && e.button==0 && pointer.magnitude<=120)
            {
                GUIUtility.hotControl=control;paperWheelAngle=angle;paperWheelRotation=shift;
                SetPaperShift(packet,draft,shift);e.Use();
            }
            if(e.type==EventType.MouseDrag && GUIUtility.hotControl==control)
            {
                paperWheelRotation+=Mathf.DeltaAngle(paperWheelAngle,angle)*26/360;
                paperWheelAngle=angle;
                int rotated=(Mathf.RoundToInt(paperWheelRotation)%26+26)%26;
                if(rotated!=shift)SetPaperShift(packet,draft,rotated);
                e.Use();
            }
            if(e.rawType==EventType.MouseUp && GUIUtility.hotControl==control)
            {GUIUtility.hotControl=0;e.Use();}
            if(e.type==EventType.ScrollWheel && pointer.magnitude<=120 && e.delta.y!=0)
            {SetPaperShift(packet,draft,shift+(e.delta.y>0?1:-1));e.Use();}
            if(DeskPaperButton(new Rect(110,539,34,31),"−"))SetPaperShift(packet,draft,shift-1);
            if(DeskPaperButton(new Rect(392,539,34,31),"+"))SetPaperShift(packet,draft,shift+1);
            trial=draft.TrialShift(packet.Ciphertext);shift=trial??0;
            Disc(center+new Vector2(3,4),120,new Color(.24f,.19f,.10f,.16f));
            Disc(center,120,FieldUI.Hex("88724A"));
            Disc(center,118,FieldUI.Hex("DDC998"));
            Disc(center,92,FieldUI.Hex("A4926D"));
            Disc(center,90,FieldUI.Hex("F3E8CC"));
            Disc(center,64,FieldUI.Hex("C2AF86"));
            Disc(center,62,FieldUI.Hex("E7D8B5"));
            for(int i=0;i<26;i++)
            {
                float a=i*Mathf.PI*2/26;
                var radial=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
                var outer=center+radial*105;var inner=center+radial*77;
                FieldUI.Wire(center+radial*114,center+radial*118,NotebookInk,.7f);
                if(i==shift && trial.HasValue)
                {
                    Disc(outer,11,NotebookInk);Disc(inner,10,PencilBlue);
                    FieldUI.Wire(center+radial*88,center+radial*94,PencilBlue,2);
                }
                bool aligned=i==shift && trial.HasValue;
                ui.Text(new Rect(outer.x-11,outer.y-11,22,22),((char)('A'+i)).ToString(),16,aligned?FieldUI.Paper:NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
                ui.Text(new Rect(inner.x-10,inner.y-10,20,20),((char)('A'+(i-shift+26)%26)).ToString(),14,aligned?FieldUI.Paper:PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
            }
            ui.Text(new Rect(center.x-58,center.y-36,116,20),"SHIFT",13,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
            ui.Text(new Rect(center.x-58,center.y-16,116,39),trial.HasValue?shift.ToString("00"):"—",32,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
            ui.Text(new Rect(center.x-58,center.y+26,116,18),trial.HasValue?((char)('A'+shift))+" → A":"TURN TO TRY",12,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
        }
        private void DrawAnalystObservations(Transmission packet,PaperAttempt draft)
        {
            var evidence=new CipherEvidence(packet.Ciphertext);
            ui.Text(new Rect(1072,162,420,27),"LETTER COUNTS / TALLER = MORE",16,NotebookInk,ui.Mono);
            int maximum=Math.Max(1,evidence.Counts.Max());
            for(int i=0;i<26;i++)
            {
                float x=1073+i*16.1f,height=57f*evidence.Counts[i]/maximum;
                FieldUI.Fill(new Rect(x,262-height,10,height),PencilBlue);
                ui.Text(new Rect(x-1,268,15,17),((char)('A'+i)).ToString(),11,NotebookInk,ui.Mono);
            }
            ui.Text(new Rect(1072,293,420,23),evidence.Letters.Length+" letters / match score "+evidence.Coincidence.ToString("F3"),15,PencilBlue,ui.Mono);
            ui.Text(new Rect(1072,322,420,25),"English ≈ 0.067; random ≈ 0.038. A clue, not proof.",13,PencilBlue,ui.Serif,true);
            ui.Text(new Rect(1072,347,420,18),evidence.RepeatedGroups.Split('/')[0].Trim(),12,PencilBlue,ui.Mono);
        }
        private void DrawAnalystGuide(PaperAttempt draft)
        {
            string method,action,example,tool;
            switch(draft.method)
            {
                case PaperMethod.Shift:
                    method="ONE SHIFT / CAESAR";
                    action="Drag or scroll the wheel on your paper. Use − / + for one step. The inner letters show your reading; the outer letters are cipher text.";
                    example="TRAINING: DWWDFN → ATTACK\nD → A shifts every letter back 3.";
                    tool="wheel";break;
                case PaperMethod.Vigenere:
                    method="REPEATING KEY / VIGENÈRE";
                    action="Set the trial period to a possible keyword length. A guess follows every position with the same key letter.";
                    example="TRAINING: period 3 groups positions\n1, 4, 7… under the same shift.";
                    tool="periods";break;
                case PaperMethod.Substitution:
                    method="LETTER REPLACEMENTS";
                    action="Guess beneath a letter. Every copy of that cipher symbol gets your replacement. Revise contradictory words.";
                    example="TRAINING: ZGGZXP → ATTACK\nBoth G symbols must become T.";
                    tool="alphabets";break;
                case PaperMethod.Columns:
                    method="REARRANGE THE MESSAGE";
                    action="Use the column board to choose a width and read order. Rebuild the rows; letters and digits keep their values.";
                    example="TRAINING: width 3, order 3 1 2\nTK00AAA6TCT0 → ATTACKAT0600";
                    tool="columns";break;
                default:
                    method="START WITH A HYPOTHESIS";
                    action="Pencil changes one blank at a time. Try One shift for a fixed rotation, or choose another method above.";
                    example="TRAINING: DWWDFN → ATTACK\nOne shift turns D → A and W → T.";
                    tool="alphabets";break;
            }
            ui.Text(new Rect(1072,435,420,26),method,17,NotebookInk,ui.Mono);
            ui.Text(new Rect(1072,477,420,95),action,20,NotebookInk,ui.Serif,true);
            ui.Text(new Rect(1072,592,420,55),example,15,PencilBlue,ui.Mono,true);
            string next=draft.method==PaperMethod.Shift?
                "A pencil guess also sets the wheel. Check the whole reading, including numbers. Use this shift in Python if needed.":
                "Check your full reading, including numbers. Write the final order on the dispatch sheet.";
            ui.Text(new Rect(1072,663,420,67),next,18,NotebookInk,ui.Serif,true);
            if(DeskPaperButton(new Rect(1072,737,420,31),"Open "+CipherBenchTools.All.First(t=>t.Id==tool).Name+" →"))
            {
                if(NotebookPacket!=null){SelectPacket(NotebookPacket);Bench.tool=tool;BenchChanged();}
                SetRoomFocus(RoomFocus.Cipher);
            }
        }
        private void DrawDeskWriting(Rect rect,string field,string value,string placeholder,int size)
        {
            for(float y=rect.y+size+6;y<rect.yMax;y+=size+7)
                FieldUI.Wire(new Vector2(rect.x,y),new Vector2(rect.xMax,y),new Color(.31f,.46f,.56f,.22f),.7f);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){paperField=field;paperCaret=value.Length;paperSelectAll=false;}
            if(paperField==field)
            {
                if(paperSelectAll)FieldUI.Fill(rect,new Color(.3f,.47f,.56f,.12f));
                if((int)(Time.unscaledTime*2)%2==0)value=value.Insert(Mathf.Clamp(paperCaret,0,value.Length),"|");
            }
            ui.Text(rect,value.Length==0?placeholder:value,size,value.Length==0?FieldUI.Hex("A1967F"):PencilBlue,ui.Mono,true);
        }
        private void DrawPencilSheet(Rect rect,PaperDrawing drawing)
        {
            for(float y=rect.y+22;y<rect.yMax;y+=27)
                FieldUI.Wire(new Vector2(rect.x,y),new Vector2(rect.xMax,y),new Color(.31f,.46f,.56f,.20f),.7f);
            FieldUI.Wire(new Vector2(rect.x+24,rect.y),new Vector2(rect.x+24,rect.yMax),new Color(.61f,.25f,.22f,.22f),1);
            foreach(var stroke in drawing.strokes)
            {
                for(int i=1;i<stroke.points.Count;i++)
                {
                    var a=stroke.points[i-1];var b=stroke.points[i];
                    FieldUI.Wire(new Vector2(rect.x+a.x*rect.width,rect.y+a.y*rect.height),
                        new Vector2(rect.x+b.x*rect.width,rect.y+b.y*rect.height),new Color(.22f,.27f,.29f,.72f),1.6f);
                }
                if(stroke.points.Count==1)
                {var p=stroke.points[0];FieldUI.Fill(new Rect(rect.x+p.x*rect.width,rect.y+p.y*rect.height,2,2),PencilBlue);}
            }
            var e=Event.current;
            if(e.type==EventType.MouseDown && e.button==0 && rect.Contains(e.mousePosition))
            {drawing.BeginEdit(!eraser);markingPaper=true;paperField="";e.Use();}
            if(markingPaper && (e.type==EventType.MouseDrag || e.type==EventType.Used) && rect.Contains(e.mousePosition))
            {
                float x=(e.mousePosition.x-rect.x)/rect.width,y=(e.mousePosition.y-rect.y)/rect.height;
                if(eraser)drawing.Erase(x,y,.035f);else drawing.Point(x,y);
                DirtyNotebook();
                if(e.type!=EventType.Used)e.Use();
                if(modeledRoom!=null)OfficeSfx(OfficeSound.Pencil,modeledRoom.view.transform.position);
            }
            if(e.rawType==EventType.MouseUp)markingPaper=false;
            if(rect.Contains(e.mousePosition) && e.type==EventType.Repaint)
            {
                var p=e.mousePosition;
                if(eraser)FieldUI.Border(new Rect(p.x-7,p.y-5,14,10),PencilBlue);
                else FieldUI.Wire(p+new Vector2(2,-3),p+new Vector2(17,-28),FieldUI.Hex("AF8239"),4);
            }
        }
        private BookTargetProbe[] AnalystDeskProbeTargets()
        {
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            var targets=new System.Collections.Generic.List<BookTargetProbe>();
            Action<string,int,float,float> add=(action,index,x,y)=>targets.Add(new BookTargetProbe
            {action=action,index=index,x=(Screen.width-1600*scale)/2+x*scale,y=(Screen.height-900*scale)/2+y*scale});
            add("Reference",0,160,123);add("BlankSheet",0,344,123);
            add("Guide",0,537,123);add("NotesTab",0,1390,402);
            add("Previous",0,1302,123);add("Next",0,1451,123);
            for(int n=0;n<5;n++)add("PaperMethod",n,192+n*174,237);
            bool shift=NotebookPacket!=null && PaperDraft.method==PaperMethod.Shift;
            int columns=shift?24:40;
            for(int n=0;n<columns*3;n++)add("PaperGuess",n,(shift?468:123)+n%columns*21.4f,407+n/columns*56);
            float sheetX=shift?455:110;
            add("PaperPreviousPage",0,sheetX+17,557);add("PaperNextPage",0,sheetX+322,557);
            if(shift && !blankAnalysis)
            {
                add("PaperShiftLess",0,127,554);add("PaperShiftMore",0,409,554);
                add("PaperShiftWheel",0,PaperWheelCenter.x,PaperWheelCenter.y-77);
            }
            add("PaperNotes",0,1280,505);add("PaperTranscription",0,540,652);
            add("PaperCheck",0,468,751);add("PaperScript",0,223,751);
            add("PaperCopy",0,910,180);add("PaperPriorDraft",0,650,180);add("PaperNextDraft",0,816,180);
            add("Pencil",0,1132,444);add("Eraser",0,1263,444);add("Undo",0,1413,444);
            return targets.ToArray();
        }

    }
}
