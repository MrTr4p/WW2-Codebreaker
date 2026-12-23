using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private bool PaperWorkbenchOpen => notebookMethod == CipherHandbook.Methods.Length;
        private string paperField = "", paperNotice = "";
        private int paperCursor, paperCaret;
        private bool paperSelectAll;
        private Vector2 paperNotesScroll;
        private const int PaperPageSize = 120;
        private int ActivePaperPageSize => analystDesk && PaperDraft.method == PaperMethod.Shift ? 72 : PaperPageSize;
        private PaperAttempt PaperDraft => notebook.Worksheet(notebookPacket).Current;
        private static readonly string[] PaperLabels = { "PENCIL", "SHIFT", "VIGENERE", "SUBST", "COLUMNS" };

        private bool PaperButton(Rect rect, string label, bool active = false)
        {
            NotebookFill(rect, active ? FieldUI.Hex("C8D2C5") : FieldUI.Hex("E0D8C3"));
            NotebookBorder(rect, FieldUI.Hex("A79D82"), .7f);
            NotebookText(new Rect(rect.x+4,rect.y+6,rect.width-8,rect.height-3),label,12,NotebookInk,ui.Mono,false,TextAnchor.UpperCenter);
            return NotebookTouch(rect,label);
        }

        private void DrawPaperWorkbench(Transmission packet)
        {
            NotebookText(new Rect(198,144,385,22),"NJ-004 / ANALYST'S WORKING PAPERS",11,NotebookInk,ui.Mono);
            NotebookText(new Rect(198,169,548,39),"PAPER WORKBENCH",27,NotebookInk,ui.Mono);
            NotebookText(new Rect(840,144,385,26),"PATTERNS & CHOSEN TESTS",17,NotebookInk,ui.Mono);
            NotebookText(new Rect(840,175,440,24),packet==null?"Awaiting an intercepted message":packet.FileName+" / MISSION "+packet.SessionNumber,13,PencilBlue,ui.Mono);
            if(packet==null)
            {
                NotebookText(new Rect(198,244,548,230),"File an inner-cipher intercept to start a worksheet.\n\nEach message keeps its own pencil drafts. Circle patterns, test a repeating period, or reconstruct columns.\n\nUse the reference tabs for methods and worked examples.",21,NotebookInk,ui.Sans,true);
                return;
            }
            if(PaperButton(new Rect(1285,170,43,30),"‹"))ChangeNotebookPacket(-1);
            if(PaperButton(new Rect(1340,170,43,30),"›"))ChangeNotebookPacket(1);
            // Packet navigation must finish before reading the next message's draft.
            packet=NotebookPacket;
            var sheet=notebook.Worksheet(packet.Id);var draft=sheet.Current;
            if(PaperButton(new Rect(198,220,43,29),"‹"))ChangePaperDraft(sheet,-1);
            NotebookText(new Rect(250,227,148,22),"DRAFT "+(sheet.active+1)+" / "+sheet.attempts.Count,12,PencilBlue,ui.Mono);
            if(PaperButton(new Rect(400,220,43,29),"›"))ChangePaperDraft(sheet,1);
            if(PaperButton(new Rect(453,220,133,29),"COPY DRAFT"))
            {if(sheet.attempts.Count<12){sheet.NewDraft();paperField="";DirtyNotebook();}else paperNotice="Twelve drafts filed. Reuse a draft or remove one.";}
            if(PaperButton(new Rect(596,220,152,29),"REMOVE DRAFT"))
            {
                if(sheet.attempts.Count>1){sheet.attempts.RemoveAt(sheet.active);sheet.active=Math.Min(sheet.active,sheet.attempts.Count-1);paperField="";DirtyNotebook();}
                else paperNotice="Keep one draft. Use Backspace to erase pencil marks.";
            }
            draft=sheet.Current;
            NotebookText(new Rect(198,261,550,22),"CLICK A BLANK + TYPE  /  BACKSPACE ERASES",12,PencilBlue,ui.Mono);
            DrawPaperLetterSheet(packet,draft);
            NotebookText(new Rect(198,613,548,23),"PENCIL NOTES / WHY DOES THIS TEST FIT?",12,PencilBlue,ui.Mono);
            for(int line=0;line<3;line++)NotebookWire(new Vector2(198,659+line*20),new Vector2(746,659+line*20),FieldUI.Hex("C3BDA8"),.6f);
            DrawPaperField(new Rect(198,639,548,63),"notes",draft.notes,"Write your reasoning…",15);
            NotebookText(new Rect(198,713,550,20),"Your pencil marks stay with this intercept.",12,FieldUI.Hex("79674D"),ui.Mono,true);

            if(PaperButton(new Rect(198,738,270,25),"WRITE / RUN PYTHON →"))OpenPaperScript(packet);

            for(int i=0;i<PaperLabels.Length;i++)
                if(PaperButton(new Rect(840+i*109,220,103,29),PaperLabels[i],(int)draft.method==i) && (int)draft.method!=i)
                {
                    if(sheet.attempts.Count>=12){paperNotice="Remove an old draft to try another method.";continue;}
                    sheet.NewDraft();draft=sheet.Current;draft.method=(PaperMethod)i;
                    draft.guesses=draft.key="";draft.width=Math.Max(2,draft.width);draft.page=draft.gridPage=0;
                    paperField="";paperCursor=0;paperNotice="New test draft; previous pencil marks are filed.";DirtyNotebook();
                }
            string label=draft.method==PaperMethod.Shift?"TRIAL SHIFT / 0–25":draft.method==PaperMethod.Vigenere?"TRIAL KEYWORD / A–Z":
                draft.method==PaperMethod.Columns?"COLUMN READ ORDER / E.G. 3 1 4 2":"PENCIL SCOPE";
            NotebookText(new Rect(840,260,540,21),label,12,PencilBlue,ui.Mono);
            if(draft.method==PaperMethod.Pencil || draft.method==PaperMethod.Substitution)
                NotebookText(new Rect(840,286,535,31),draft.method==PaperMethod.Pencil?"Each blank is independent.":"Your guess follows every matching cipher letter.",14,NotebookInk,ui.Mono,true);
            else
            {
                DrawPaperField(new Rect(840,283,356,31),"key",draft.key,"Write a test key…",16);
                if(PaperButton(new Rect(1206,283,177,31),"APPLY TEST"))ApplyPaperTest(packet,draft);
            }
            NotebookText(new Rect(840,326,540,21),"HIGHLIGHT A LETTER OR GROUP",12,PencilBlue,ui.Mono);
            DrawPaperField(new Rect(840,349,192,29),"pattern",draft.pattern,"e.g. ABC",16);
            int[] matches=draft.Matches(packet.Ciphertext);
            NotebookText(new Rect(1043,354,340,25),matches.Length+" occurrences",13,NotebookInk,ui.Mono);
            string positions=matches.Length==0?"Type a group or click a printed cipher letter.":
                "Positions: "+string.Join(", ",matches.Take(9).Select(n=>(n+1).ToString()))+(matches.Length>9?" …":"")+
                "\nGaps: "+(matches.Length<2?"need two occurrences":string.Join(", ",matches.Skip(1).Zip(matches,(a,b)=>(a-b).ToString()).Take(9)));
            NotebookText(new Rect(840,383,540,36),positions,12,NotebookInk,ui.Mono,true);
            DrawPaperGrid(packet,draft);
            NotebookText(new Rect(840,641,540,20),"WORKING READING / YOUR PENCIL MARKS",11,PencilBlue,ui.Mono);
            string reading=draft.Reading(packet.Ciphertext);
            var lines=NotebookLines(reading,66);
            for(int i=0;i<Math.Min(3,lines.Count);i++)NotebookText(new Rect(840,663+i*16,540,19),lines[i],13,NotebookInk,ui.Mono);
            var verdict=PaperReadingStatus(packet,reading);
            NotebookText(new Rect(840,710,540,26),verdict==null?(paperNotice.Length==0?"Check your reading before filing the dispatch.":paperNotice):
                verdict.Correct?(verdict.IsOrder?"DECRYPTION VERIFIED / READY TO FILE":"DECRYPTION VERIFIED / SUPPORTING TRAFFIC"):verdict.Message,11,
                verdict==null?PencilBlue:VerdictColor(verdict),ui.Mono,true);
            if(PaperButton(new Rect(840,734,263,25),"CHECK DECRYPTION"))CheckPlayerReading(packet,reading);
            if(PaperButton(new Rect(1120,734,263,25),"ATTACH TO DISPATCH →"))
            {
                if(reading.Contains("_")){paperNotice="Fill the remaining blanks before attaching.";return;}
                try
                {
                    CheckPlayerReading(packet,reading);
                    SaveCipherNotebook();plaintext=reading;
                    File.WriteAllText(Path.Combine(Terminal.Workspace,"notes","decrypted.txt"),reading+"\n");
                    SetRoomFocus(RoomFocus.Report);
                }
                catch(Exception ex) when(ex is IOException || ex is UnauthorizedAccessException){paperNotice="Could not attach: "+ex.Message;}
            }
        }

        private void ChangePaperDraft(PaperWorksheet sheet,int delta)
        {sheet.active=Mathf.Clamp(sheet.active+delta,0,sheet.attempts.Count-1);paperField="";paperNotice="";paperCursor=0;DirtyNotebook();}

        private void DrawPaperLetterSheet(Transmission packet,PaperAttempt draft)
        {
            string symbols=draft.Symbols(packet.Ciphertext),guesses=draft.Guesses(packet.Ciphertext);
            int pages=Math.Max(1,(symbols.Length+PaperPageSize-1)/PaperPageSize);
            draft.page=Mathf.Clamp(draft.page,0,pages-1);
            int start=draft.page*PaperPageSize;int[] matches=draft.Matches(packet.Ciphertext);
            int patternLength=draft.Symbols(draft.pattern).Length;
            for(int local=0;local<PaperPageSize && local+start<symbols.Length;local++)
            {
                int position=start+local;float x=200+local%24*22.5f,y=292+local/24*53;
                var cipherRect=new Rect(x,y,21,23);var guessRect=new Rect(x,y+24,21,24);
                if(matches.Any(p=>position>=p && position<p+patternLength))NotebookFill(cipherRect,FieldUI.Hex("E6C77D"));
                if(paperField=="guess"&&paperCursor==position)NotebookFill(guessRect,FieldUI.Hex("C8D2C5"));
                NotebookText(cipherRect,symbols[position].ToString(),16,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
                NotebookText(guessRect,guesses[position].ToString(),16,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
                NotebookWire(new Vector2(x,y+48),new Vector2(x+19,y+48),FieldUI.Hex("B1AB95"),.7f);
                if(NotebookTouch(cipherRect,"HIGHLIGHT THIS SYMBOL")){draft.pattern=symbols[position].ToString();paperField="";DirtyNotebook();}
                if(NotebookTouch(guessRect,"PENCIL A GUESS")){paperField="guess";paperCursor=position;paperSelectAll=false;}
            }
            if(PaperButton(new Rect(198,566,43,28),"‹")){draft.page=Math.Max(0,draft.page-1);paperField="";DirtyNotebook();}
            NotebookText(new Rect(250,572,420,22),"SYMBOLS "+(symbols.Length==0?0:start+1)+"–"+Math.Min(start+PaperPageSize,symbols.Length)+" / "+symbols.Length,12,PencilBlue,ui.Mono);
            if(PaperButton(new Rect(705,566,43,28),"›")){draft.page=Math.Min(pages-1,draft.page+1);paperField="";DirtyNotebook();}
        }

        private void DrawPaperGrid(Transmission packet,PaperAttempt draft)
        {
            if(PaperButton(new Rect(840,429,33,27),"−"))ChangePaperWidth(draft,-1);
            NotebookText(new Rect(880,435,180,22),"WIDTH / "+draft.width,12,PencilBlue,ui.Mono);
            NotebookText(new Rect(1073,435,133,22),draft.method==PaperMethod.Columns?
                (PaperAttempt.TryOrder(draft.key,draft.width,out _)?"TRIAL ROWS":"RAW ROWS"):"PERIOD GRID",10,PencilBlue,ui.Mono);
            if(PaperButton(new Rect(1030,429,33,27),"+"))ChangePaperWidth(draft,1);
            string grid=draft.Grid(packet.Ciphertext);
            int rows=(grid.Length+draft.width-1)/draft.width,maxPage=Math.Max(0,(rows-1)/6);
            draft.gridPage=Mathf.Clamp(draft.gridPage,0,maxPage);
            if(PaperButton(new Rect(1210,429,33,27),"‹")){draft.gridPage=Math.Max(0,draft.gridPage-1);DirtyNotebook();}
            NotebookText(new Rect(1248,436,91,22),(draft.gridPage+1)+" / "+(maxPage+1),11,PencilBlue,ui.Mono);
            if(PaperButton(new Rect(1349,429,33,27),"›")){draft.gridPage=Math.Min(maxPage,draft.gridPage+1);DirtyNotebook();}
            float cell=540f/draft.width;
            for(int col=0;col<draft.width;col++)
            {
                if(PaperButton(new Rect(840+col*cell,464,cell-3,23),(col+1).ToString(),draft.column==col)){draft.column=col;DirtyNotebook();}
                for(int row=0;row<6;row++)
                {
                    int at=(draft.gridPage*6+row)*draft.width+col;if(at>=grid.Length)continue;
                    var rect=new Rect(840+col*cell,490+row*20,cell-3,20);
                    if(draft.column==col)NotebookFill(rect,new Color(.55f,.65f,.58f,.18f));
                    NotebookText(rect,grid[at].ToString(),14,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
                }
            }
            string column=new string(grid.Where((c,i)=>i%draft.width==draft.column).ToArray());
            var counts=new CipherEvidence(column);
            string tally=string.Join(" ",Enumerable.Range(0,26).Where(i=>counts.Counts[i]>0).OrderByDescending(i=>counts.Counts[i]).Take(7).Select(i=>((char)('A'+i))+":"+counts.Counts[i]));
            NotebookText(new Rect(840,614,540,22),"COL "+(draft.column+1)+"  "+tally+"  IC "+counts.Coincidence.ToString("F3",System.Globalization.CultureInfo.InvariantCulture),11,PencilBlue,ui.Mono);
        }

        private void ChangePaperWidth(PaperAttempt draft,int delta)
        {
            draft.width=Mathf.Clamp(draft.width+delta,draft.method==PaperMethod.Columns?2:1,12);
            draft.column=Math.Min(draft.column,draft.width-1);draft.gridPage=0;paperField="";
            paperNotice="Grid width changed; existing pencil marks retained.";DirtyNotebook();
        }

        private void ApplyPaperTest(Transmission packet,PaperAttempt draft)
        {if(draft.Apply(packet.Ciphertext,out paperNotice)){DirtyNotebook();CheckPlayerReading(packet,draft.Reading(packet.Ciphertext));}paperField="";}

        private void DrawPaperField(Rect rect,string field,string value,string placeholder,int size)
        {
            NotebookFill(rect,paperField==field?new Color(.55f,.65f,.58f,.13f):new Color(.45f,.43f,.35f,.06f));
            NotebookWire(new Vector2(rect.x,rect.yMax),new Vector2(rect.xMax,rect.yMax),FieldUI.Hex("A79D82"));
            if(NotebookTouch(rect,"WRITE "+field.ToUpperInvariant()))
            {paperField=field;paperCaret=value.Length;paperSelectAll=false;}
            if(value.Length==0&&paperField!=field){NotebookText(rect,placeholder,size,FieldUI.Hex("7D8B82"),ui.Mono);return;}
            if(paperField==field)
            {
                if(paperSelectAll)NotebookFill(rect,new Color(.3f,.47f,.56f,.12f));
                if((int)(Time.unscaledTime*2)%2==0)value=value.Insert(Mathf.Clamp(paperCaret,0,value.Length),"|");
            }
            if(field=="notes")DrawNotebookLongText(rect,value,size,ref paperNotesScroll);
            else NotebookText(new Rect(rect.x+3,rect.y+4,rect.width-6,rect.height),value,size,PencilBlue,ui.Mono);
        }

        private string PaperText(PaperAttempt draft) => paperField=="key"?draft.key:paperField=="pattern"?draft.pattern:paperField=="transcription"?draft.transcription:draft.notes;
        private void SetPaperText(PaperAttempt draft,string value)
        {
            if(paperField=="key"){draft.key=value;paperVerification=null;}
            else if(paperField=="pattern")draft.pattern=value;
            else if(paperField=="transcription"){draft.transcription=value;paperVerification=null;}
            else draft.notes=value;
            int line=NotebookLines(value.Substring(0,Mathf.Clamp(paperCaret,0,value.Length)),59).Count-1;
            paperNotesScroll.y=Math.Max(0,line-2);DirtyNotebook();
        }
        private void InsertPaperCharacter(char c)
        {
            if(NotebookPacket==null||paperField.Length==0)return;
            var draft=PaperDraft;
            if(paperField=="guess")
            {
                if(c=='\b'){paperCursor=Math.Max(0,paperCursor-1);draft.SetGuess(NotebookPacket.Ciphertext,paperCursor,'_');}
                else if(char.IsLetterOrDigit(c)||c=='_'||c==' ')
                {
                    char value=char.ToUpperInvariant(c);
                    if(value>127 || (char.IsDigit(value)&&draft.method!=PaperMethod.Columns))return;
                    draft.SetGuess(NotebookPacket.Ciphertext,paperCursor,value);
                    paperCursor=Math.Min(draft.Symbols(NotebookPacket.Ciphertext).Length-1,paperCursor+1);
                }
                else return;
                draft.page=paperCursor/ActivePaperPageSize;DirtyNotebook();return;
            }
            string valueText=PaperText(draft);paperCaret=Mathf.Clamp(paperCaret,0,valueText.Length);
            if(paperSelectAll){valueText="";paperCaret=0;paperSelectAll=false;}
            if(c=='\b'){if(paperCaret>0)valueText=valueText.Remove(--paperCaret,1);}
            else if(!char.IsControl(c)||(c=='\n'&&(paperField=="notes"||paperField=="transcription")))
            {
                int limit=paperField=="notes"||paperField=="transcription"?1200:paperField=="pattern"?12:40;
                if(valueText.Length>=limit)return;
                valueText=valueText.Insert(paperCaret++,c.ToString());
            }
            else return;
            SetPaperText(draft,valueText);
        }
        private bool HandlePaperKeys(Event e)
        {
            if(NotebookPacket==null||paperField.Length==0)return false;
            var draft=PaperDraft;
            if(paperField=="shift-wheel")
            {
                if(e.keyCode==KeyCode.LeftArrow || e.keyCode==KeyCode.RightArrow)
                    SetPaperShift(NotebookPacket,draft,(draft.TrialShift(NotebookPacket.Ciphertext)??0)+(e.keyCode==KeyCode.RightArrow?1:-1));
                else return false;
                e.Use();return true;
            }
            if((e.control||e.command)&&e.keyCode==KeyCode.V)
            {foreach(char c in GUIUtility.systemCopyBuffer??"")InsertPaperCharacter(c);}
            else if((e.control||e.command)&&e.keyCode==KeyCode.A && paperField!="guess")paperSelectAll=true;
            else if(e.keyCode==KeyCode.Backspace)InsertPaperCharacter('\b');
            else if(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter)
            {if(paperField=="key")ApplyPaperTest(NotebookPacket,draft);else if(paperField=="notes"||paperField=="transcription")InsertPaperCharacter('\n');else paperField="";}
            else if(paperField=="guess")
            {
                if(e.keyCode==KeyCode.LeftArrow)paperCursor=Math.Max(0,paperCursor-1);
                if(e.keyCode==KeyCode.RightArrow)paperCursor=Math.Min(draft.Symbols(NotebookPacket.Ciphertext).Length-1,paperCursor+1);
                if(e.keyCode==KeyCode.Delete){draft.SetGuess(NotebookPacket.Ciphertext,paperCursor,'_');DirtyNotebook();}
                draft.page=paperCursor/ActivePaperPageSize;
            }
            else
            {
                string value=PaperText(draft);
                if(e.keyCode==KeyCode.LeftArrow){paperCaret=Math.Max(0,paperCaret-1);paperSelectAll=false;}
                if(e.keyCode==KeyCode.RightArrow){paperCaret=Math.Min(value.Length,paperCaret+1);paperSelectAll=false;}
                if(e.keyCode==KeyCode.Home){paperCaret=0;paperSelectAll=false;}
                if(e.keyCode==KeyCode.End){paperCaret=value.Length;paperSelectAll=false;}
                if(e.keyCode==KeyCode.Delete)
                {if(paperSelectAll){value="";paperCaret=0;paperSelectAll=false;}else if(paperCaret<value.Length)value=value.Remove(paperCaret,1);SetPaperText(draft,value);}
            }
            if(!(e.control||e.command) && e.keyCode!=KeyCode.Backspace && e.character!='\n'&&e.character!='\r'&&e.character!=0)InsertPaperCharacter(e.character);
            e.Use();return true;
        }
    }
}
