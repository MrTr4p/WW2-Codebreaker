using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private CipherNotebook notebook=new CipherNotebook();
        private int notebookMethod,notebookPacket=-1,evidenceId=-1;
        private CipherEvidence notebookEvidence;
        private bool notebookDirty;
        private float notebookSaveAt,notebookOpenedAt,notebookTurnAt=-10;
        private Vector2 notebookCipherScroll,notebookNoteScroll;
        private HeldAnalystBook heldNotebook;
        private Vector2 notebookPointer;
        private bool notebookPointing,notebookWriting,notebookSelectAll;
        private int notebookCaret;
        private static readonly Color NotebookInk=FieldUI.Hex("292920"),PencilBlue=FieldUI.Hex("3E5058"),CrossoutRed=FieldUI.Hex("913B32");
        private string NotebookPath => Path.Combine(Terminal.Workspace,"notes","cipher-notebook.json");
        private Transmission NotebookPacket => Mission.Captured.FirstOrDefault(p=>p.Id==notebookPacket);

        private void ResetCipherNotebook()
        {
            analystDesk=analystGuide=true;blankAnalysis=eraser=markingPaper=false;
            notebook=new CipherNotebook();notebookMethod=CipherHandbook.Methods.Length;notebookPacket=evidenceId=-1;
            notebookEvidence=null;notebookDirty=false;notebookTurnAt=-10;
            notebookCipherScroll=notebookNoteScroll=Vector2.zero;
            notebookWriting=notebookSelectAll=false;notebookCaret=0;
            paperField="";paperCursor=0;paperNotice="";
            if(heldNotebook!=null)heldNotebook.SetOpen(false);
        }
        private void OpenCipherNotebook()
        {
            // A closed book remembers its case. A deliberately selected new intercept takes precedence.
            if(selected!=null)notebookPacket=selected.Id;
            else if(NotebookPacket==null && Mission.Captured.Any(p=>p.SessionNumber==Mission.SessionNumber))notebookPacket=Mission.Captured.First(p=>p.SessionNumber==Mission.SessionNumber).Id;
            notebookOpenedAt=Time.realtimeSinceStartup;
            if(modeledRoom!=null)
            {
                CancelOfficeCarry();
                if(heldNotebook==null)
                {
                    var prop=new GameObject("First-person intelligence case file");prop.transform.SetParent(modeledRoom.view.transform,false);
                    heldNotebook=prop.AddComponent<HeldAnalystBook>();
                    heldNotebook.Initialize(modeledRoom.view,modeledRoom.Find(OfficeAction.Analysis).transform);
                }
                heldNotebook.SetOpen(!analystDesk);
            }
            if(analystDesk)notebookMethod=CipherHandbook.Methods.Length;
            NotebookRustle();
        }
        private void NotebookRustle()
        {
            if(modeledRoom!=null)OfficeSfx(OfficeSound.Paper,modeledRoom.view.transform.position+modeledRoom.view.transform.forward*.7f);
            else Click();
        }
        private void DirtyNotebook()
        { notebookDirty=true;notebookSaveAt=Time.realtimeSinceStartup+.7f; }
        private void SaveCipherNotebook()
        {
            if(!notebookDirty || Terminal==null)return;
            try
            {
                string temp=NotebookPath+".tmp";
                File.WriteAllText(temp,JsonUtility.ToJson(notebook,true));
                File.Copy(temp,NotebookPath,true);File.Delete(temp);
                notebookDirty=false;
            }
            catch(IOException ex){notebookSaveAt=Time.realtimeSinceStartup+5;Notify("Could not file the analyst notes: "+ex.Message);}
            catch(UnauthorizedAccessException ex){notebookSaveAt=Time.realtimeSinceStartup+5;Notify("Could not file the analyst notes: "+ex.Message);}
        }
        private void TurnNotebook(int method)
        {
            method=Mathf.Clamp(method,0,CipherHandbook.Methods.Length);
            if(method==notebookMethod)return;
            if(!analystDesk && heldNotebook!=null && !heldNotebook.Interactive)return;
            if(heldNotebook!=null && !analystDesk)heldNotebook.Flip(method>notebookMethod);
            analystDesk=method==CipherHandbook.Methods.Length;markingPaper=false;
            SaveCipherNotebook();notebookMethod=method;notebookTurnAt=Time.realtimeSinceStartup;
            paperField="";paperNotice="";
            notebookNoteScroll=Vector2.zero;notebookWriting=false;if(Event.current!=null)GUI.FocusControl(null);NotebookRustle();
        }
        private void ChangeNotebookPacket(int delta)
        {
            int index=Mission.Captured.FindIndex(p=>p.Id==notebookPacket);
            if(Mission.Captured.Count==0)return;
            int next=Mathf.Clamp(index+delta,0,Mission.Captured.Count-1);
            SaveCipherNotebook();SelectPacket(Mission.Captured[next]);notebookPacket=selected.Id;
            notebookCipherScroll=notebookNoteScroll=Vector2.zero;
            notebookWriting=false;
            paperField="";paperNotice="";
            GUI.FocusControl(null);NotebookRustle();
        }
        private void HandleCipherNotebookKeys(Event e)
        {
            if(PaperWorkbenchOpen && (analystDesk || heldNotebook==null || heldNotebook.Interactive) && HandlePaperKeys(e))return;
            if(heldNotebook!=null)
            {
                if(!heldNotebook.Interactive){e.Use();return;}
                if(notebookWriting){HandleNotebookWriting(e);return;}
            }
            if(GUI.GetNameOfFocusedControl()=="analyst-reason")return;
            if(e.keyCode==KeyCode.RightArrow){TurnNotebook(notebookMethod+1);e.Use();}
            else if(e.keyCode==KeyCode.LeftArrow){TurnNotebook(notebookMethod-1);e.Use();}
            else if(e.keyCode==KeyCode.PageDown){ChangeNotebookPacket(1);e.Use();}
            else if(e.keyCode==KeyCode.PageUp){ChangeNotebookPacket(-1);e.Use();}
        }
        private void DrawCipherNotebook()
        {
            if(NotebookPacket==null && Mission.Captured.Any(p=>p.SessionNumber==Mission.SessionNumber))notebookPacket=Mission.Captured.First(p=>p.SessionNumber==Mission.SessionNumber).Id;
            var packet=NotebookPacket;
            if(analystDesk || PaperWorkbenchOpen){analystDesk=true;DrawAnalystDesk();return;}
            var reference=PaperWorkbenchOpen?null:CipherHandbook.Methods[notebookMethod];
            if(packet!=null && evidenceId!=packet.Id)
            { notebookEvidence=new CipherEvidence(packet.Ciphertext);evidenceId=packet.Id; }

            Matrix4x4 old=GUI.matrix;
            bool physical=heldNotebook!=null;
            if(physical)
            {
                GUI.matrix=Matrix4x4.identity;
                notebookPointing=heldNotebook.Pointer(Event.current.mousePosition,out notebookPointer);
                GUI.matrix=old;
                if(Event.current.type==EventType.Repaint)heldNotebook.Print.Begin();
                if(Event.current.type==EventType.MouseDown && notebookPointing && !new Rect(840,631,540,67).Contains(notebookPointer))notebookWriting=false;
            }
            float opening=physical?1:Mathf.SmoothStep(0,1,(Time.realtimeSinceStartup-notebookOpenedAt)/.35f);
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(800,450+(1-opening)*110,0),Quaternion.Euler(0,0,(1-opening)*-3),Vector3.one*(.90f+.1f*opening))*Matrix4x4.Translate(new Vector3(-800,-450,0));
            if(!physical)
            {
            NotebookFill(new Rect(159,117,1290,685),new Color(0,0,0,.38f));
            NotebookFill(new Rect(143,105,1294,680),FieldUI.Hex("54332A"));
            NotebookBorder(new Rect(151,113,1278,664),FieldUI.Hex("99724B"),2);
            NotebookFill(new Rect(165,123,617,643),FieldUI.Hex("E4D5B3"));
            NotebookFill(new Rect(802,123,612,643),FieldUI.Hex("EFE2C5"));
            for(int i=0;i<6;i++)
            {
                NotebookFill(new Rect(778+i*4,124,4,641),new Color(.20f,.14f,.08f,.13f-Mathf.Abs(2.5f-i)*.025f));
                NotebookFill(new Rect(166,768+i*1.5f,615,1),FieldUI.Hex("BCAB88"));
                NotebookFill(new Rect(803,768+i*1.5f,610,1),FieldUI.Hex("BCAB88"));
            }
            }
            else
            {
                NotebookFill(HeldAnalystBook.LeftPage,FieldUI.Hex("E9E4D5"));
                NotebookFill(HeldAnalystBook.RightPage,FieldUI.Hex("F0EBDD"));
                NotebookFill(new Rect(850,8,550,94),FieldUI.Hex("E2D8C1"));
                NotebookText(new Rect(870,20,515,26),"COUNTERINTELLIGENCE / NJ-004",20,NotebookInk,ui.Mono);
                NotebookBorder(new Rect(870,53,507,36),CrossoutRed,2);
                NotebookText(new Rect(888,59,480,30),"CONFIDENTIAL / CASE FILE",22,CrossoutRed,ui.Mono);
                NotebookFill(new Rect(185,82,220,41),FieldUI.Hex("C3A375"));
                NotebookText(new Rect(199,92,202,26),"CASE NO. NJ-004",13,NotebookInk,ui.Mono);
                // Typed archival sheets, file rules and a stamped restriction label.
                NotebookWire(new Vector2(198,211),new Vector2(747,211),NotebookInk,1.1f);
                NotebookWire(new Vector2(838,205),new Vector2(1381,205),NotebookInk,1.1f);
                NotebookBorder(new Rect(590,139,158,23),CrossoutRed,1.2f);
                NotebookText(new Rect(599,144,151,19),"CONFIDENTIAL",12,CrossoutRed,ui.Mono);
                NotebookWire(new Vector2(198,697),new Vector2(747,697),FieldUI.Hex("B3A68A"),.7f);
            }
            DrawNotebookTabs(packet);
            reference=PaperWorkbenchOpen?null:CipherHandbook.Methods[notebookMethod];
            if(PaperWorkbenchOpen)DrawPaperWorkbench(packet);
            else
            {
            NotebookText(new Rect(197,144,385,22),"NJ-004 / CRYPTANALYSIS DIVISION",11,NotebookInk,ui.Mono);
            NotebookText(new Rect(197,169,440,41),reference.Name.ToUpperInvariant(),27,NotebookInk,ui.Mono);
            DrawCipherSketch(reference.Id,new Vector2(694,180));
            NotebookText(new Rect(198,222,550,21),reference.Family,12,FieldUI.Hex("686451"),ui.Mono);
            NotebookText(new Rect(198,256,548,70),reference.Mechanism,16,NotebookInk,ui.Mono,true);
            NotebookFill(new Rect(194,333,554,65),FieldUI.Hex("DCD5C3"));
            NotebookText(new Rect(208,343,525,50),reference.Example,14,NotebookInk,ui.Mono,true);
            NotebookSection(414,"01 / IDENTIFYING CHARACTERISTICS",reference.LookFor);
            NotebookSection(505,"02 / EXAMINATION PROCEDURE",reference.Test);
            NotebookSection(602,"03 / GROUNDS FOR ELIMINATION",reference.Against);
            NotebookText(new Rect(198,705,548,46),reference.Caution,13,FieldUI.Hex("79674D"),ui.Mono,true);
            DrawNotebookCase(packet,reference);
            }
            if(!physical)NotebookText(new Rect(171,790,1220,24),"← →  Index tabs     PgUp / PgDn  Intercept slips     Pencil marks are your hypotheses. Revisit them whenever new evidence arrives.",13,FieldUI.Paper,ui.Mono);
            // A paper leaf sweeps back to the binding when the reference tab is turned.
            float turn=(Time.realtimeSinceStartup-notebookTurnAt)/.24f;
            if(!physical && turn>=0 && turn<1 && Event.current.type==EventType.Repaint)
            {
                float width=(1-turn)*570;
                NotebookFill(new Rect(802-width,126,width,637),new Color(.95f,.90f,.77f,.84f));
                NotebookFill(new Rect(798-width,126,4,637),new Color(.32f,.23f,.12f,.2f));
            }
            if(physical && Event.current.type==EventType.Repaint)heldNotebook.Print.End();
            GUI.matrix=old;
        }
        private void NotebookSection(float y,string heading,string body)
        {
            NotebookText(new Rect(198,y,540,22),heading,12,FieldUI.Hex("8D6540"),ui.Mono);
            NotebookText(new Rect(198,y+25,548,64),body,15,NotebookInk,ui.Mono,true);
        }
        private void DrawNotebookTabs(Transmission packet)
        {
            string[] labels={"CAESAR","ATBASH","RAILS","AFFINE","SUBST","COLS","VIG","PAIRS","XOR","AES","PAPER"};
            for(int i=0;i<=CipherHandbook.Methods.Length;i++)
            {
                bool workbench=i==CipherHandbook.Methods.Length;
                var tab=heldNotebook!=null?HeldAnalystBook.TabRect(i):new Rect(179+i*(1235f/(CipherHandbook.Methods.Length+1)),84,1235f/(CipherHandbook.Methods.Length+1)-5,41);
                bool current=i==notebookMethod;
                NotebookFill(tab,current?FieldUI.Hex("DFCCA3"):FieldUI.Hex("BDA277"));
                NotebookFill(new Rect(tab.x,tab.y,tab.width,3),current?CrossoutRed:FieldUI.Hex("8B795B"));
                var verdict=packet==null||workbench?CipherVerdict.Unexamined:notebook.Verdict(packet.Id,CipherHandbook.Methods[i].Id);
                NotebookText(new Rect(tab.x+4,tab.y+3,tab.width-7,tab.height-4),heldNotebook!=null?(i+1).ToString("00")+" "+labels[i]:labels[i],heldNotebook!=null?11:12,verdict==CipherVerdict.RuledOut?CrossoutRed:NotebookInk,ui.Mono);
                if(verdict==CipherVerdict.RuledOut)NotebookWire(new Vector2(tab.x+8,tab.y+28),new Vector2(tab.xMax-10,tab.y+16),CrossoutRed,1.5f);
                if(verdict==CipherVerdict.Possible)NotebookText(new Rect(tab.xMax-25,tab.y+8,24,26),"?",22,PencilBlue,ui.Sans);
                if(NotebookTouch(tab,"TURN REFERENCE TAB"))TurnNotebook(i);
            }
        }
        private void DrawNotebookCase(Transmission packet,CipherReference reference)
        {
            NotebookText(new Rect(839,144,409,26),"EXHIBIT / INTERCEPT ANALYSIS",14,NotebookInk,ui.Mono);
            int remaining=packet==null?CipherHandbook.Methods.Length:CipherHandbook.Methods.Count(m=>notebook.Verdict(packet.Id,m.Id)!=CipherVerdict.RuledOut);
            NotebookText(new Rect(839,175,480,24),remaining+" / "+CipherHandbook.Methods.Length+" methods still on the table",14,PencilBlue,ui.Sans);
            if(NotebookTouch(new Rect(839,170,430,29),"OPEN PAPER WORKBENCH"))TurnNotebook(CipherHandbook.Methods.Length);
            if(packet==null)
            {
                NotebookText(new Rect(841,237,515,150),"No evidence filed yet.\n\nR-01 sees tunnel metadata only. On T-02, use tunnel inspect, trust both endpoints, then insert the proxy with mitm. Its first inner message will appear here.",23,NotebookInk,ui.Sans,true);
                NotebookText(new Rect(841,438,515,140),"Start with the reference tabs. Compare observations, try a hypothesis, then record what supports or contradicts it.\n\nOne clue is rarely enough.",21,NotebookInk,ui.Sans,true);
                return;
            }
            int index=Mission.Captured.FindIndex(p=>p.Id==packet.Id);
            NotebookText(new Rect(1248,144,135,25),(index+1)+" / "+Mission.Captured.Count,13,PencilBlue,ui.Mono,false,TextAnchor.MiddleRight);
            NotebookText(new Rect(1298,175,30,30),"‹",28,NotebookInk,ui.Sans);
            NotebookText(new Rect(1350,175,30,30),"›",28,NotebookInk,ui.Sans);
            if(NotebookTouch(new Rect(1284,170,49,34),"PREVIOUS INTERCEPT SLIP"))ChangeNotebookPacket(-1);
            if(NotebookTouch(new Rect(1337,170,49,34),"NEXT INTERCEPT SLIP"))ChangeNotebookPacket(1);
            NotebookFill(new Rect(831,214,555,113),FieldUI.Hex("E5DDC6"));
            NotebookBorder(new Rect(831,214,555,113),FieldUI.Hex("B7AD93"),.7f);
            NotebookText(new Rect(847,224,520,21),packet.FileName+" / "+MissionSimulation.ChannelName(packet.Channel),12,FieldUI.Hex("8D7958"),ui.Mono);
            var cipherStyle=ui.Style(15,NotebookInk,ui.Mono,true);
            float textHeight=Mathf.Max(68,cipherStyle.CalcHeight(new GUIContent(packet.Ciphertext),496));
            if(heldNotebook!=null)DrawNotebookLongText(new Rect(847,249,529,71),packet.Ciphertext,15,ref notebookCipherScroll);
            else
            {
                notebookCipherScroll=GUI.BeginScrollView(new Rect(847,249,529,71),notebookCipherScroll,new Rect(0,0,497,textHeight));
                GUI.Label(new Rect(0,0,497,textHeight),packet.Ciphertext,cipherStyle);GUI.EndScrollView();
            }
            var evidence=notebookEvidence;
            NotebookText(new Rect(841,339,541,23),evidence.Letters.Length+" LETTERS   "+evidence.Digits+" DIGITS   "+evidence.Spaces+" SPACES",12,NotebookInk,ui.Mono);
            DrawNotebookFrequency(evidence);
            NotebookText(new Rect(841,450,542,21),"COINCIDENCE  "+evidence.Coincidence.ToString("F3",System.Globalization.CultureInfo.InvariantCulture),13,PencilBlue,ui.Mono);
            string observation=reference.Id=="vigenere"?"Column IC  "+string.Join("  ",Enumerable.Range(2,5).Select(p=>p+":"+evidence.PeriodCoincidence[p].ToString("F2",System.Globalization.CultureInfo.InvariantCulture))):
                evidence.RepeatedGroups;
            NotebookText(new Rect(841,481,540,39),observation,13,NotebookInk,ui.Mono,true);
            bool explainingIC=new Rect(838,446,545,31).Contains(NotebookPointer);
            NotebookText(new Rect(841,525,540,22),explainingIC?"IC: chance two sampled letters match. English ≈ .067; uniform ≈ .038.":
                evidence.Letters.Length<100?"Short sample. Counts suggest tests; they do not identify a cipher.":
                "IC ≈ .067 in typical English; ≈ .038 for uniform A–Z. Not a verdict.",14,FieldUI.Hex("8D7958"),ui.Sans,true);
            var note=notebook.Entry(packet.Id,reference.Id);
            DrawNotebookVerdict(new Rect(840,558,168,29),"UNEXAMINED",CipherVerdict.Unexamined,note);
            DrawNotebookVerdict(new Rect(1020,558,150,29),"POSSIBLE",CipherVerdict.Possible,note);
            DrawNotebookVerdict(new Rect(1190,558,180,29),"RULED OUT",CipherVerdict.RuledOut,note);
            NotebookText(new Rect(841,603,525,22),"PENCIL NOTES / WHY DOES IT FIT, OR FAIL?",12,FieldUI.Hex("8D7958"),ui.Mono);
            for(int i=0;i<3;i++)NotebookFill(new Rect(840,649+i*23,534,1),new Color(.39f,.44f,.43f,.22f));
            var noteStyle=PaperInput(17);
            float noteHeight=Mathf.Max(65,noteStyle.CalcHeight(new GUIContent(note.reason),506));
            if(heldNotebook!=null)DrawNotebookWriting(note);
            else
            {
                notebookNoteScroll=GUI.BeginScrollView(new Rect(840,631,540,67),notebookNoteScroll,new Rect(0,0,508,noteHeight));
                GUI.SetNextControlName("analyst-reason");
                string edited=GUI.TextArea(new Rect(0,0,508,noteHeight),note.reason,1200,noteStyle);GUI.EndScrollView();
                if(edited!=note.reason){note.reason=edited;DirtyNotebook();}
            }
            string footer=remaining==0?"All methods crossed out. Revisit a mark or consider a different system.":"Notes stay with this intercept. Click any pencil mark to reconsider.";
            NotebookText(new Rect(841,706,535,23),footer,13,remaining==0?CrossoutRed:PencilBlue,ui.Sans,true);
            NotebookText(new Rect(841,737,320,21),notebookDirty?"Filing notes…":"NJ-004 / CASE NOTES FILED",11,FieldUI.Hex("8D7958"),ui.Mono);
            NotebookText(new Rect(1173,733,213,26),"TO THE CIPHER BENCH →",12,PencilBlue,ui.Mono);
            if(NotebookTouch(new Rect(1164,728,224,32),"TAKE INTERCEPT TO THE BRASS WHEEL"))
            { SelectPacket(packet);SetRoomFocus(RoomFocus.Cipher); }
        }
        private void DrawNotebookFrequency(CipherEvidence evidence)
        {
            NotebookText(new Rect(841,363,160,21),"LETTER COUNTS",11,FieldUI.Hex("8D7958"),ui.Mono);
            int maximum=Math.Max(1,evidence.Counts.Max());
            for(int i=0;i<26;i++)
            {
                float x=842+i*20.5f,height=57f*evidence.Counts[i]/maximum;
                NotebookFill(new Rect(x,426-height,12,height),PencilBlue);
                NotebookText(new Rect(x-2,430,18,18),((char)('A'+i)).ToString(),10,NotebookInk,ui.Mono);
                var rect=new Rect(x-2,367,20,77);
                if(rect.Contains(NotebookPointer))
                    NotebookText(new Rect(1001,363,372,21),((char)('A'+i))+"  "+evidence.Counts[i]+" / "+evidence.Letters.Length+" letters",12,PencilBlue,ui.Mono,false,TextAnchor.MiddleRight);
            }
            NotebookFill(new Rect(840,427,535,1),FieldUI.Hex("B7A483"));
        }
        private void DrawNotebookVerdict(Rect rect,string label,CipherVerdict value,CipherCaseNote note)
        {
            Color ink=value==CipherVerdict.RuledOut?CrossoutRed:PencilBlue;
            var square=new Rect(rect.x,rect.y+3,17,17);
            NotebookBorder(square,FieldUI.Hex("9E8C6B"));
            if(note.verdict==value)
            {
                NotebookWire(new Vector2(rect.x+2,rect.y+11),new Vector2(rect.x+8,rect.y+18),ink,2);
                NotebookWire(new Vector2(rect.x+8,rect.y+18),new Vector2(rect.x+20,rect.y),ink,2);
            }
            NotebookText(new Rect(rect.x+27,rect.y+3,rect.width-27,25),label,12,ink,ui.Mono);
            if(NotebookTouch(rect,"PENCIL A HYPOTHESIS"))
            { note.verdict=value;DirtyNotebook();GUI.FocusControl(null);if(modeledRoom!=null)OfficeSfx(OfficeSound.Pencil,modeledRoom.view.transform.position); }
        }
    }
}
