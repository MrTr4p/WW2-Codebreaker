using System;
using System.Linq;
using System.IO;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private bool benchEvidenceOpen,benchOperationsOpen,benchWheelFocused;
        private Vector2 benchEvidenceScroll;
        private Vector2 benchKnownScroll,benchReferenceScroll;
        private float benchWheelLastAngle,benchWheelRotation;
        private string nextOperation="all";

        private string BenchText(Rect rect,string value,string name,int limit=256,bool letters=false,int size=19)
        {
            FieldUI.Fill(rect,FieldUI.Hex("FBF4E4"));FieldUI.Border(rect,FieldUI.Hex("B5A17A"));
            GUI.SetNextControlName(name);
            string next=GUI.TextField(rect,value??"",limit,PaperInput(size));
            if(letters)next=CipherText.Letters(next);
            if(next!=value)BenchChanged();
            return next;
        }
        private void TurnPeriodColumn(CipherBenchState state,int step)
        {
            var chars=CipherText.Letters(state.keyword).PadRight(state.period,'A').Substring(0,state.period).ToCharArray();
            chars[state.column]=(char)('A'+CipherText.Mod(chars[state.column]-'A'+step));
            state.keyword=new string(chars);BenchChanged();
        }
        private void DrawBenchWheel(CipherBenchState state)
        {
            int shift=state.WheelShift;
            var center=new Vector2(301,561);var e=Event.current;
            int control=GUIUtility.GetControlID("bench-rotary-ring".GetHashCode(),FocusType.Keyboard);
            Vector2 pointer=e.mousePosition-center;
            float angle=Mathf.Atan2(pointer.x,-pointer.y)*Mathf.Rad2Deg;
            if(GUI.enabled)
            {
                if(e.type==EventType.MouseDown && e.button==0 && pointer.magnitude<=103)
                { GUIUtility.hotControl=control;GUI.FocusControl(null);benchWheelFocused=true;benchWheelLastAngle=angle;benchWheelRotation=state.wheelSteps;e.Use(); }
                if(e.type==EventType.MouseDrag && GUIUtility.hotControl==control)
                {
                    benchWheelRotation+=Mathf.DeltaAngle(benchWheelLastAngle,angle)*26/360;benchWheelLastAngle=angle;
                    int delta=Mathf.RoundToInt(benchWheelRotation)-state.wheelSteps;
                    if(delta!=0){state.TurnWheel(delta);BenchChanged();}e.Use();
                }
                if(e.rawType==EventType.MouseUp && GUIUtility.hotControl==control){GUIUtility.hotControl=0;e.Use();}
                if(e.type==EventType.ScrollWheel && pointer.magnitude<=103)
                {state.TurnWheel(e.delta.y>0?1:-1);BenchChanged();e.Use();}
                if(e.type==EventType.KeyDown && benchWheelFocused && string.IsNullOrEmpty(GUI.GetNameOfFocusedControl()) && (e.keyCode==KeyCode.LeftArrow||e.keyCode==KeyCode.RightArrow))
                {state.TurnWheel(e.keyCode==KeyCode.RightArrow?1:-1);BenchChanged();e.Use();}
                if(DeskPaperButton(new Rect(486,573,85,38),"−")){state.TurnWheel(-1);BenchChanged();}
                if(DeskPaperButton(new Rect(584,573,85,38),"+")){state.TurnWheel(1);BenchChanged();}
                if(DeskPaperButton(new Rect(685,573,240,38),"Reset inner ring")){state.wheelSteps=0;BenchChanged();}
                shift=state.WheelShift;
            }
            Disc(center+new Vector2(3,4),137,new Color(0,0,0,.22f));
            Disc(center,136,FieldUI.Hex("524C40"));Disc(center,132,FieldUI.Hex("D9C599"));
            Disc(center,106,FieldUI.Hex("6C6554"));Disc(center,102,FieldUI.Hex("EEE1BE"));
            Disc(center,61,FieldUI.Hex("A89772"));Disc(center,58,FieldUI.Hex("ECE3D0"));
            for(int i=0;i<26;i++)
            {
                float outerAngle=i*2*Mathf.PI/26,innerAngle=(i+shift)*2*Mathf.PI/26;
                var outer=center+new Vector2(Mathf.Sin(outerAngle),-Mathf.Cos(outerAngle))*120;
                var inner=center+new Vector2(Mathf.Sin(innerAngle),-Mathf.Cos(innerAngle))*83;
                Disc(inner,12,FieldUI.Hex("BBA87D"));Disc(inner,10,FieldUI.Hex("F9F0D9"));
                ui.Text(new Rect(outer.x-11,outer.y-12,22,24),((char)('A'+i)).ToString(),17,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
                ui.Text(new Rect(inner.x-10,inner.y-11,20,22),((char)('A'+i)).ToString(),16,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
            }
            ui.Text(new Rect(center.x-50,center.y-40,100,22),"SHIFT",14,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
            ui.Text(new Rect(center.x-50,center.y-17,100,43),shift.ToString("00"),35,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
            ui.Text(new Rect(center.x-50,center.y+28,100,21),"SAVED",12,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
            ui.Text(new Rect(486,446,470,116),"OUTER / FIXED CIPHER ALPHABET\nINNER / YOUR ROTATING READING\nDrag the inner finger holes.\nScroll or use ← / → for a step.",18,PencilBlue,ui.Mono,true);
            ui.Text(new Rect(486,633,470,57),"SHIFT = "+shift+"   /   NET STEPS = "+state.wheelSteps+"\nOuter letter → aligned inner letter.",18,NotebookInk,ui.Mono,true);
        }
        private void DrawBenchMirror()
        {
            ui.Text(new Rect(110,444,850,30),"INTERCEPT ABOVE / MIRRORED READING BELOW",16,PencilBlue,ui.Mono);
            for(int i=0;i<26;i++)
            {
                float x=110+i*33;
                FieldUI.Fill(new Rect(x,490,30,43),FieldUI.Hex("DAC79E"));
                ui.Text(new Rect(x,490,30,43),CipherText.Alphabet[i].ToString(),20,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
                FieldUI.Wire(new Vector2(x+15,539),new Vector2(x+15,570),PencilBlue,1);
                ui.Text(new Rect(x,579,30,43),CipherText.Alphabet[25-i].ToString(),20,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);
            }
            ui.Text(new Rect(110,655,850,40),"A ↔ Z   B ↔ Y   C ↔ X     /     Applying the mirror twice restores the source.",17,NotebookInk,ui.Mono,true);
        }
        private void DrawBenchRails(CipherBenchState state)
        {
            if(DeskPaperButton(new Rect(110,438,40,30),"−")){state.rails=Math.Max(2,state.rails-1);BenchChanged();}
            ui.Text(new Rect(166,442,240,30),"RAILS / "+state.rails,17,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(408,438,40,30),"+")){state.rails=Math.Min(8,state.rails+1);BenchChanged();}
            string reading=RailFenceCipher.Transform(selected?.Ciphertext,state.rails,true);
            const int count=26;int pages=Math.Max(1,(reading.Length+count-1)/count);state.page=Mathf.Clamp(state.page,0,pages-1);
            float dy=150f/Math.Max(1,state.rails-1);
            Vector2? previous=null;
            for(int n=0;n<count && state.page*count+n<reading.Length;n++)
            {
                int index=state.page*count+n;var point=new Vector2(125+n*32,494+RailFenceCipher.RailAt(index,state.rails)*dy);
                if(previous.HasValue)FieldUI.Wire(previous.Value,point,FieldUI.Hex("B9AA88"),1.5f);
                Disc(point,12,FieldUI.Hex("EEE2C5"));ui.Text(new Rect(point.x-12,point.y-13,24,26),reading[index].ToString(),18,PencilBlue,ui.Mono,false,TextAnchor.MiddleCenter);previous=point;
            }
            if(DeskPaperButton(new Rect(110,666,40,28),"‹")){state.page=Math.Max(0,state.page-1);BenchChanged();}
            ui.Text(new Rect(170,672,630,28),"ZIGZAG PAGE "+(state.page+1)+" / "+pages+"   /   Symbols follow the connected path",14,NotebookInk,ui.Mono);
            if(DeskPaperButton(new Rect(927,666,40,28),"›")){state.page=Math.Min(pages-1,state.page+1);BenchChanged();}
        }
        private void DrawBenchAffine(CipherBenchState state)
        {
            ui.Text(new Rect(110,443,850,31),"ENCRYPT: y = (a × x + b) mod 26     /     A=0, B=1 … Z=25",18,PencilBlue,ui.Mono);
            int index=Array.IndexOf(AffineCipher.Multipliers,state.multiplier);
            if(DeskPaperButton(new Rect(110,501,42,35),"−")){state.multiplier=AffineCipher.Multipliers[CipherText.Mod(index-1,12)];BenchChanged();}
            ui.Text(new Rect(170,506,270,31),"MULTIPLIER a = "+state.multiplier,18,NotebookInk,ui.Mono);
            if(DeskPaperButton(new Rect(447,501,42,35),"+")){state.multiplier=AffineCipher.Multipliers[CipherText.Mod(index+1,12)];BenchChanged();}
            if(DeskPaperButton(new Rect(548,501,42,35),"−")){state.offset=CipherText.Mod(state.offset-1);BenchChanged();}
            ui.Text(new Rect(607,506,285,31),"OFFSET b = "+state.offset,18,NotebookInk,ui.Mono);
            if(DeskPaperButton(new Rect(925,501,42,35),"+")){state.offset=CipherText.Mod(state.offset+1);BenchChanged();}
            string map=AffineCipher.Transform(CipherText.Alphabet,state.multiplier,state.offset,true);
            ui.Text(new Rect(110,570,850,26),"CIPHER → READING UNDER YOUR SETTINGS",14,PencilBlue,ui.Mono);
            for(int i=0;i<26;i++)ui.Text(new Rect(110+i*33,610,31,57),CipherText.Alphabet[i]+"\n"+map[i],18,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
        }
        private void DrawBenchPlayfair(CipherBenchState state)
        {
            ui.Text(new Rect(110,440,180,29),"TRIAL KEYWORD",14,PencilBlue,ui.Mono);
            state.playfairKeyword=BenchText(new Rect(305,434,350,34),state.playfairKeyword,"bench-playfair",24,true);
            string square;try{square=PlayfairCipher.Square(state.playfairKeyword);}catch(ArgumentException){square="_________________________";}
            string cipher=CipherText.Letters(selected?.Ciphertext).Replace('J','I');int pairs=cipher.Length/2;
            state.pair=Mathf.Clamp(state.pair,0,Math.Max(0,pairs-1));string chosen=pairs==0?"":cipher.Substring(state.pair*2,2);
            for(int i=0;i<25;i++)
            {
                var cell=new Rect(110+i%5*43,480+i/5*41,39,37);
                bool highlight=square[i]!='_' && chosen.Contains(square[i]);
                FieldUI.Fill(cell,highlight?FieldUI.Hex("C5D5BF"):FieldUI.Hex("E1D3B4"));
                ui.Text(cell,square[i]=='I'?"I/J":square[i].ToString(),18,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
            }
            int first=(state.pair/18)*18;
            for(int i=first;i<Math.Min(pairs,first+18);i++)
                if(DeskPaperButton(new Rect(370+(i-first)%6*97,480+(i-first)/6*39,86,31),cipher.Substring(i*2,2),state.pair==i)){state.pair=i;BenchChanged();}
            if(DeskPaperButton(new Rect(370,609,45,29),"‹")){state.pair=Math.Max(0,state.pair-18);BenchChanged();}
            if(DeskPaperButton(new Rect(900,609,45,29),"›")){state.pair=Math.Min(Math.Max(0,pairs-1),state.pair+18);BenchChanged();}
            string detail="Enter a keyword, then select a pair.";
            if(chosen.Length==2 && square[0]!='_')
            {
                int a=square.IndexOf(chosen[0]),b=square.IndexOf(chosen[1]);
                string rule=a/5==b/5?"SAME ROW / move left":a%5==b%5?"SAME COLUMN / move up":"RECTANGLE / exchange columns";
                detail="PAIR "+(state.pair+1)+": "+chosen+" → "+PlayfairCipher.Transform(chosen,state.playfairKeyword,true)+"\n"+rule;
            }
            ui.Text(new Rect(370,648,580,48),detail,17,PencilBlue,ui.Mono,true);
        }
        private void DrawBenchAes(CipherBenchState state)
        {
            if(selected==null){ui.Text(new Rect(110,442,850,55),"Capture and pin a CBC1 intercept first.",18,PencilBlue,ui.Mono);return;}
            var attack=state.oracle??(state.oracle=new OracleWorkbench());
            try{attack.Prepare(selected.Ciphertext);}catch(ArgumentException ex){ui.Text(new Rect(110,442,850,60),ex.Message,18,PencilBlue,ui.Mono);return;}
            var blocks=AesCipher.OracleBlocks(selected.Ciphertext);
            if(DeskPaperButton(new Rect(110,438,40,30),"−")){attack.block=Math.Max(1,attack.block-1);attack.valid=false;BenchChanged();}
            ui.Text(new Rect(165,442,490,28),"BLOCK "+attack.block+" / "+(blocks.Length-1)+(attack.Position<0?"  COMPLETE":"  BYTE "+attack.Position+"  PAD "+(16-attack.Position).ToString("x2")),17,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(665,438,40,30),"+")){attack.block=Math.Min(blocks.Length-1,attack.block+1);attack.valid=false;BenchChanged();}
            ui.Text(new Rect(110,478,450,23),"PLAINTEXT GUESS / HEX",14,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(725,438,240,30),"Inspect blocks / edit"))
            {oracleRaw=string.Join(" ",blocks[attack.block-1].Select(b=>b.ToString("x2")));oracleInspectorOpen=true;}
            if(DeskPaperButton(new Rect(725,476,240,28),"Probe history"))oracleHistoryOpen=true;
            string before=attack.guess;
            attack.guess=BenchText(new Rect(110,508,100,34),attack.guess,"bench-aes-guess",2);
            if(before!=attack.guess)attack.valid=false;
            if(DeskPaperButton(new Rect(230,508,250,34),"Send padding probe"))OracleBenchAction(()=>attack.Test(OracleBenchQuery));
            if(DeskPaperButton(new Rect(500,508,265,34),"Confirm & keep byte"))OracleBenchAction(()=>attack.Keep(OracleBenchQuery));
            ui.Text(new Rect(110,552,850,28),"RECOVERED / "+attack.BlockDisplay(),15,NotebookInk,ui.Mono);
            string forged="Choose an incomplete block to construct a probe.";
            try{forged="FORGED PREVIOUS / "+AesCipher.Hex(attack.Probe());}catch(ArgumentException){}
            ui.Text(new Rect(110,588,850,29),forged,15,PencilBlue,ui.Mono);
            ui.Text(new Rect(110,625,850,44),attack.response+"\nPROBES "+Mission.OracleQueries(selected.Id)+" / "+PaddingOracle.QueryLimit+"  |  512 probes = 1 mission second",16,NotebookInk,ui.Mono,true);
            if(DeskPaperButton(new Rect(110,674,390,29),"Import Python attack reading"))
                OracleBenchAction(()=>{
                    string recovered=Terminal.ReadDecryption()?.TrimEnd('\r','\n');
                    if(!Mission.VerifyDecryption(selected.Id,recovered).Correct)throw new ArgumentException("Run a complete attack for this intercept first.");
                    byte[] plaintext=System.Text.Encoding.UTF8.GetBytes(recovered.TrimEnd('\r','\n'));
                    int padding=16-plaintext.Length%16;
                    attack.recovered=AesCipher.Hex(plaintext.Concat(Enumerable.Repeat((byte)padding,padding)).ToArray());
                    attack.valid=false;attack.reading=recovered;attack.response="Complete Python attack reading imported. Check it on paper.";
                });
        }
        private bool[] OracleBenchQuery(string target,string[] previous)
        {
            var result=Mission.QueryPadding(selected.Id,selected.SessionNumber,target,previous);
            Mission.SpendOracleTime();return result;
        }
        private void OracleBenchAction(Action action)
        {
            try{action();BenchChanged();}
            catch(ArgumentException ex){Bench.oracle.valid=false;Bench.oracle.response=ex.Message;BenchChanged();}
        }
        private void DrawBenchXor(CipherBenchState state)
        {
            ui.Text(new Rect(110,442,850,25),"KNOWN CALIBRATION TEXT / A-Z AND DIGITS",14,PencilBlue,ui.Mono);
            string known=BenchMultiline(new Rect(110,475,855,64),state.xorKnown,6000,ref benchKnownScroll);
            if(known!=state.xorKnown){state.xorKnown=known;BenchChanged();}
            ui.Text(new Rect(110,552,850,25),"MATCHING CALIBRATION CIPHERTEXT / HEX BYTES",14,PencilBlue,ui.Mono);
            string reference=BenchMultiline(new Rect(110,581,855,64),state.xorReference,18000,ref benchReferenceScroll);
            if(reference!=state.xorReference){state.xorReference=reference;BenchChanged();}
            if(DeskPaperButton(new Rect(110,660,340,33),"Load public calibration evidence"))LoadXorEvidence();
            string info="PAD = known bytes XOR reference bytes";
            try {var pad=XorCipher.RecoverPad(state.xorReference,state.xorKnown);info="PAD / "+pad.Length+" bytes   "+CipherText.Hex(pad.Take(8).ToArray())+" …";}catch(ArgumentException){}
            ui.Text(new Rect(470,662,495,37),info,15,PencilBlue,ui.Mono,true);
        }
        private string BenchMultiline(Rect rect,string text,int limit,ref Vector2 scroll)
        {
            FieldUI.Fill(rect,FieldUI.Hex("FBF4E4"));FieldUI.Border(rect,FieldUI.Hex("B5A17A"));
            var style=PaperInput(15);float width=rect.width-24;
            float height=Math.Max(rect.height-4,style.CalcHeight(new GUIContent(text??""),width)+8);
            scroll=GUI.BeginScrollView(new Rect(rect.x+3,rect.y+2,rect.width-6,rect.height-4),scroll,new Rect(0,0,width,height));
            string result=GUI.TextArea(new Rect(0,0,width,height),text??"",limit,style);GUI.EndScrollView();return result;
        }
        private void LoadXorEvidence()
        {
            if(selected==null || string.IsNullOrEmpty(selected.KnownCipher)){benchNotice="This intercept has no known calibration. Read the field evidence.";return;}
            Bench.xorKnown=selected.KnownText;Bench.xorReference=selected.KnownCipher;BenchChanged();
        }
        private void OpenBenchPython()
        {
            OpenPaperScript(selected);
            if(!AtComputer || CurrentDesk==null || CurrentDesk.Running)return;
            var state=Bench;
            string method=state.tool=="wheel"?"caesar":state.tool=="alphabets"?"substitution":state.tool=="periods"?"vigenere":state.tool=="rails"?"railfence":state.tool;
            string key=state.tool=="wheel"?state.WheelShift.ToString():state.tool=="periods"?"'"+CipherText.Letters(state.keyword)+"'":state.tool=="playfair"?"'"+CipherText.Letters(state.playfairKeyword)+"'":"None";
            string order=PaperAttempt.TryOrder(state.order,state.width,out var values)?string.Join(", ",values.Select(v=>v+1)):"";
            string code=CipherPython.Template.Replace("METHOD = 'caesar'","METHOD = '"+method+"'")
                .Replace("KEY = None","KEY = "+key).Replace("A, B = 5, 0","A, B = "+state.multiplier+", "+state.offset)
                .Replace("RAILS = 3","RAILS = "+state.rails).Replace("ORDER = [3, 1, 4, 2]","ORDER = ["+order+"]")
                .Replace("MAP = ''","MAP = '"+new string((state.alphabet??"").Where(c=>c=='_'||c>='A'&&c<='Z').ToArray())+"'");
            if(method=="aes")code=CipherPython.AesTemplate;
            try
            {
                if(method=="xor")
                {
                    File.WriteAllText(Path.Combine(Terminal.Workspace,"notes","trial-known.txt"),state.xorKnown);
                    File.WriteAllText(Path.Combine(Terminal.Workspace,"notes","trial-reference.txt"),state.xorReference);
                    code=code.Replace("captures/selected-reference.txt","notes/trial-reference.txt").Replace("captures/selected-known.txt","notes/trial-known.txt");
                }
                var desk=CurrentDesk;desk.ScriptDrafts[desk.ScriptFile]=desk.Script;
                desk.ScriptFile="methods.py";desk.Script=code;desk.ScriptDrafts["methods.py"]=code;
                desk.EditorCaret=0;desk.EditorTop=0;desk.EditorSelectAll=false;
                desk.Runtime.SaveScript(code,"methods.py");
                desk.DesktopNotice=method=="aes"?"Complete forge(): include padding in the XOR. Choose your block numbers, then run the attack.":"Your instrument settings are copied into methods.py. Review, then run your trial.";
            }
            catch(IOException ex){benchNotice="Could not export your trial: "+ex.Message;}
        }
        private void DrawBenchEvidence()
        {
            FieldUI.Fill(new Rect(0,0,1600,900),new Color(0,0,0,.65f));DeskSheet(new Rect(180,105,1240,710),FieldUI.Paper);
            ui.Text(new Rect(225,137,1070,34),"FIELD EVIDENCE / "+(selected==null?"CURRENT SESSION":"INTERCEPT "+selected.Id+" / SESSION "+selected.SessionNumber),26,NotebookInk,ui.Mono);
            string evidence=selected?.Evidence??Mission.CipherEvidence;
            float height=Math.Max(510,Mathf.Ceil((evidence??"").Length/78f)*26+150);
            benchEvidenceScroll=GUI.BeginScrollView(new Rect(225,193,1140,515),benchEvidenceScroll,new Rect(0,0,1105,height));
            ui.Text(new Rect(0,0,1105,height),evidence??"No field evidence available.",19,NotebookInk,ui.Mono,true);GUI.EndScrollView();
            if(DeskPaperButton(new Rect(225,744,310,35),"Copy evidence text"))GUIUtility.systemCopyBuffer=evidence;
            if(DeskPaperButton(new Rect(555,744,395,35),"Use calibration in XOR instrument")){Bench.tool="xor";LoadXorEvidence();benchEvidenceOpen=false;}
            if(DeskPaperButton(new Rect(1070,744,295,35),"Return to instruments"))benchEvidenceOpen=false;
        }
        private void DrawCipherOperations()
        {
            FieldUI.Fill(new Rect(0,0,1600,900),new Color(0,0,0,.65f));DeskSheet(new Rect(180,105,1240,710),FieldUI.Paper);
            ui.Text(new Rect(225,134,1120,35),"CHOOSE AN OPERATION / 2 EASY · 5 MEDIUM · 3 HARD",25,NotebookInk,ui.Mono);
            ui.Text(new Rect(225,184,1120,55),"Starting creates a fresh campaign and resets its territory. Previous workspace files stay archived. Instruments and clues are available before recording starts.",20,NotebookInk,ui.Serif,true);
            if(DeskPaperButton(new Rect(225,257,1140,42),"All ten methods / progress from easy to hard",nextOperation=="all"))nextOperation="all";
            for(int i=0;i<CipherCatalogue.All.Length;i++)
            {
                var entry=CipherCatalogue.All[i];
                if(DeskPaperButton(new Rect(225+i%2*580,315+i/2*65,560,48),entry.Difficulty+" / "+entry.Name,nextOperation==entry.Id))nextOperation=entry.Id;
            }
            if(DeskPaperButton(new Rect(225,744,545,38),"Start new operation / "+nextOperation))
            {benchOperationsOpen=false;benchEvidenceOpen=false;StartMission(nextOperation);}
            if(DeskPaperButton(new Rect(820,744,545,38),"Keep current operation"))benchOperationsOpen=false;
        }
    }
}
