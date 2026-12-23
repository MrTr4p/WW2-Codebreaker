using System;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private int benchSwap=-1;
        private string benchNotice="";
        private readonly CipherBenchState emptyBench=new CipherBenchState();
        private Vector2 benchCipherScroll,benchReadingScroll;
        private CipherBenchState Bench => selected==null?emptyBench:notebook.Worksheet(selected.Id).bench;
        private static readonly Rect BenchGridArea=new Rect(110,458,860,214);

        private void BenchChanged() { DirtyNotebook();benchNotice=""; }
        private void DrawRoomCipher()
        {
            FieldUI.Fill(new Rect(0,0,1600,900),FieldUI.Hex("3A3229"));
            ui.Text(new Rect(70,25,920,45),"The cipher bench",34,FieldUI.Paper,ui.Serif);
            ui.Text(new Rect(70,78,1320,26),"1  CHOOSE A TOOL     2  ADJUST YOUR TRIAL     3  READ THE RESULT     4  COPY TO PAPER & CHECK",15,FieldUI.Hex("BEAD8D"),ui.Mono);
            ui.Text(new Rect(1150,32,370,30),"MISSION "+Mission.SessionNumber+" / "+Mission.Remaining,21,FieldUI.Paper,ui.Mono,false,TextAnchor.UpperRight);
            bool previousEnabled=GUI.enabled;GUI.enabled=previousEnabled && !benchEvidenceOpen && !benchOperationsOpen && !oracleInspectorOpen && !oracleHistoryOpen;
            var state=Bench;
            for(int i=0;i<CipherBenchTools.All.Length;i++)
            {
                var tool=CipherBenchTools.All[i];
                if(DeskPaperButton(new Rect(70+i%5*292,105+i/5*36,282,29),tool.Name,state.tool==tool.Id))
                {state.tool=tool.Id;state.page=0;benchSwap=-1;BenchChanged();GUI.FocusControl(null);}
            }
            DeskSheet(new Rect(70,184,1450,103),FieldUI.Hex("EEE3C9"));
            DeskSheet(new Rect(70,305,949,483),FieldUI.Hex("F1E9D5"));
            DeskSheet(new Rect(1045,305,475,483),FieldUI.Hex("F5EDD9"));
            ui.Text(new Rect(110,196,1300,24),selected==null?"PIN AN INTERCEPT FROM THE TELEPRINTER":selected.FileName+" / MISSION "+selected.SessionNumber+" / "+selected.Sender,16,PencilBlue,ui.Mono);
            string intercepted=selected?.Ciphertext??"Choose a tool, enter your assumptions and inspect your trial. Field evidence supplies recoverable clues for every method.";
            benchCipherScroll=GUI.BeginScrollView(new Rect(110,226,1365,50),benchCipherScroll,new Rect(0,0,1335,Math.Max(44,Mathf.Ceil(intercepted.Length/105f)*25)));
            ui.Text(new Rect(0,0,1335,Math.Max(44,Mathf.Ceil(intercepted.Length/105f)*25)),intercepted,18,NotebookInk,ui.Mono,true);GUI.EndScrollView();
            var definition=CipherBenchTools.All.FirstOrDefault(t=>t.Id==state.tool)??CipherBenchTools.All[0];
            ui.Text(new Rect(110,326,859,32),definition.Name.ToUpperInvariant(),23,NotebookInk,ui.Mono);
            ui.Text(new Rect(110,369,859,66),definition.Purpose,19,NotebookInk,ui.Serif,true);
            string reading="",reason="";bool candidate=false;
            switch(state.tool)
            {
                case "periods":DrawBenchPeriods(state);break;
                case "columns":DrawBenchColumns(state);break;
                case "alphabets":DrawBenchAlphabet(state);break;
                case "wheel":DrawBenchWheel(state);break;
                case "atbash":DrawBenchMirror();break;
                case "rails":DrawBenchRails(state);break;
                case "affine":DrawBenchAffine(state);break;
                case "playfair":DrawBenchPlayfair(state);break;
                case "xor":DrawBenchXor(state);break;
                case "aes":DrawBenchAes(state);break;
            }
            candidate=state.TryReading(selected?.Ciphertext,out reading,out reason);
            DrawBenchReading(reading,reason,candidate);
            string guidance=state.tool=="wheel" ? "Saved shift "+state.WheelShift+" / net steps "+state.wheelSteps+". Copy your reading to paper when the whole order is clear." :
                state.tool!="periods" && state.tool!="columns" && state.tool!="alphabets" ? "Use Field evidence for this intercept. Your trial is saved automatically; copy the reading to paper to check it." :
                state.tool=="periods" ? "Try lengths 2, 3, 4… Compare several columns. Similar letter patterns can support a length; a short sample can mislead." :
                state.tool=="columns" ? "A readable fragment is not enough. Check that the whole rebuilt message makes sense, including its time and place." :
                state.TrialShift.HasValue ? "YOUR TRIAL: shift "+state.TrialShift.Value+" / Python: SHIFT = "+state.TrialShift.Value+
                    ". Rotate until the WHOLE message reads naturally, then copy it to paper." :
                "Your own substitution map. Each top letter becomes its pencilled replacement. Fill unknown letters and look for consistent words.";
            ui.Text(new Rect(110,707,859,61),benchNotice.Length>0?benchNotice:guidance,18,PencilBlue,ui.Serif,true);
            if(candidate && selected!=null)
            {
                if(DeskPaperButton(new Rect(1072,733,421,33),"Copy trial reading to paper →"))CopyBenchReading(reading);
            }
            if(DeskPaperButton(new Rect(70,815,275,35),"Paper desk / pencil notes"))OpenBenchPaper();
            if(DeskPaperButton(new Rect(361,815,275,35),"Open Python Editor"))
            {
                if(selected==null)benchNotice="Pin an intercept first.";
                else {SaveCipherNotebook();OpenBenchPython();}
            }
            if(DeskPaperButton(new Rect(652,815,275,35),"Method reference folder"))
            {analystDesk=false;notebookMethod=0;SetRoomFocus(RoomFocus.Analysis);}
            if(DeskPaperButton(new Rect(943,815,275,35),"Field evidence / clues")){benchEvidenceOpen=true;benchEvidenceScroll=Vector2.zero;}
            if(DeskPaperButton(new Rect(1234,815,286,35),"Choose new operation"))benchOperationsOpen=true;
            GUI.enabled=previousEnabled;
            if(benchEvidenceOpen)DrawBenchEvidence();
            if(benchOperationsOpen)DrawCipherOperations();
            if(oracleInspectorOpen)DrawOracleInspector();
            if(oracleHistoryOpen)DrawOracleHistory();
        }
        private void DrawBenchAlphabet(CipherBenchState state)
        {
            ui.Text(new Rect(110,449,850,25),"CIPHER SYMBOL",14,PencilBlue,ui.Mono);
            for(int i=0;i<26;i++)
            {
                float x=110+i*33;
                FieldUI.Fill(new Rect(x,484,30,40),FieldUI.Hex("E1D1AA"));
                ui.Text(new Rect(x,484,30,40),CipherBenchState.Alphabet[i].ToString(),20,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
            }
            ui.Text(new Rect(110,539,850,25),"YOUR REPLACEMENT / CLICK A TILE AND TYPE A LETTER",14,PencilBlue,ui.Mono);
            string alphabet=(state.alphabet??"").PadRight(26,'_');
            var style=PaperInput(20);style.alignment=TextAnchor.MiddleCenter;
            for(int i=0;i<26;i++)
            {
                var rect=new Rect(110+i*33,574,30,40);FieldUI.Fill(rect,FieldUI.Hex("F9F2E1"));FieldUI.Border(rect,FieldUI.Hex("BCAB88"));
                GUI.SetNextControlName("bench-letter-"+i);
                string before=alphabet[i]=='_'?"":alphabet[i].ToString();
                string after=GUI.TextField(rect,before,1,style).ToUpperInvariant();
                if(after!=before && (after.Length==0 || after[0]>='A'&&after[0]<='Z'))
                {var map=alphabet.ToCharArray();map[i]=after.Length==0?'_':after[0];state.alphabet=new string(map);BenchChanged();}
            }
            if(DeskPaperButton(new Rect(110,647,220,33),"← Rotate lower strip")){state.Rotate(1);BenchChanged();}
            if(DeskPaperButton(new Rect(343,647,220,33),"Rotate lower strip →")){state.Rotate(-1);BenchChanged();}
            if(DeskPaperButton(new Rect(576,647,188,33),"Clear pencil map")){state.alphabet=new string('_',26);BenchChanged();}
            if(DeskPaperButton(new Rect(777,647,188,33),"Reset A–Z")){state.alphabet=CipherBenchState.Alphabet;BenchChanged();}
        }
        private void DrawBenchReading(string reading,string reason,bool valid)
        {
            ui.Text(new Rect(1072,326,420,30),"TRIAL / NOT YET VERIFIED",20,NotebookInk,ui.Serif);
            string display=valid?reading:"Adjust the trial settings to build a reading.";
            float height=Math.Max(238,Mathf.Ceil(display.Length/30f)*27);
            benchReadingScroll=GUI.BeginScrollView(new Rect(1072,372,420,245),benchReadingScroll,new Rect(0,0,395,height));
            ui.Text(new Rect(0,0,395,height),display,20,PencilBlue,ui.Mono,true);GUI.EndScrollView();
            ui.Text(new Rect(1072,639,420,72),reason,16,NotebookInk,ui.Serif,true);
        }
        private void DrawBenchPeriods(CipherBenchState state)
        {
            if(DeskPaperButton(new Rect(110,438,38,30),"−")){state.period=Math.Max(1,state.period-1);state.keyword=state.keyword.PadRight(state.period,'A').Substring(0,state.period);state.column=Math.Min(state.column,state.period-1);state.page=0;BenchChanged();}
            ui.Text(new Rect(163,444,239,28),"KEY LENGTH / "+state.period,16,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(408,438,38,30),"+")){state.period=Math.Min(12,state.period+1);state.keyword=state.keyword.PadRight(state.period,'A');state.page=0;BenchChanged();}
            DrawBenchGrid(state,state.Letters(selected?.Ciphertext),state.period,true,null);
            var sample=state.ColumnSample(selected?.Ciphertext);var counts=new CipherEvidence(sample);
            ui.Text(new Rect(475,440,490,33),"COLUMN "+(state.column+1)+" / coincidence "+counts.Coincidence.ToString("F3"),15,PencilBlue,ui.Mono);
            ui.Text(new Rect(110,674,195,25),"TRIAL KEYWORD",14,PencilBlue,ui.Mono);
            string priorKeyword=state.keyword;
            state.keyword=BenchText(new Rect(307,665,370,33),state.keyword,"bench-keyword",12,true);
            if(state.keyword!=priorKeyword && state.keyword.Length>0){state.period=state.keyword.Length;state.column=Math.Min(state.column,state.period-1);}
            if(DeskPaperButton(new Rect(691,665,132,33),"Column −"))TurnPeriodColumn(state,-1);
            if(DeskPaperButton(new Rect(835,665,132,33),"Column +"))TurnPeriodColumn(state,1);
        }
        private void DrawBenchColumns(CipherBenchState state)
        {
            if(DeskPaperButton(new Rect(110,438,38,30),"−")){state.SetWidth(state.width-1);benchSwap=-1;BenchChanged();}
            ui.Text(new Rect(163,444,239,28),"TRIAL WIDTH / "+state.width,16,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(408,438,38,30),"+")){state.SetWidth(state.width+1);benchSwap=-1;BenchChanged();}
            ui.Text(new Rect(475,444,495,25),benchSwap<0?"CLICK TWO STRIP HEADINGS TO SWAP":"NOW CLICK THE SECOND STRIP",13,PencilBlue,ui.Mono);
            bool valid=state.TryColumns(selected?.Ciphertext,out var grid,out _);
            PaperAttempt.TryOrder(state.order,state.width,out var order);
            DrawBenchGrid(state,valid?grid:CipherText.Alphanumeric(selected?.Ciphertext),state.width,false,valid?order:null);
            ui.Text(new Rect(110,668,246,25),"TRIAL READ ORDER",14,PencilBlue,ui.Mono);
            FieldUI.Fill(new Rect(357,663,613,31),FieldUI.Hex("F9F2E1"));
            GUI.SetNextControlName("bench-order");
            string edited=GUI.TextField(new Rect(362,663,602,31),state.order,40,PaperInput(19));
            if(edited!=state.order){state.order=edited;benchSwap=-1;BenchChanged();}
        }
        private void DrawBenchGrid(CipherBenchState state,string symbols,int width,bool periodic,int[] order)
        {
            const int rows=4;
            int pages=Math.Max(1,(symbols.Length+width*rows-1)/(width*rows));state.page=Mathf.Clamp(state.page,0,pages-1);
            float cell=860f/width;
            for(int col=0;col<width;col++)
            {
                var head=new Rect(110+col*cell,479,cell-4,30);
                if(DeskPaperButton(head,(order==null?col+1:Array.IndexOf(order,col)+1).ToString(),periodic?state.column==col:benchSwap==col))
                {
                    if(periodic){state.column=col;BenchChanged();}
                    else if(benchSwap<0)benchSwap=col;
                    else {state.Swap(benchSwap,col);benchSwap=-1;BenchChanged();}
                }
                for(int row=0;row<rows;row++)
                {
                    int index=(state.page*rows+row)*width+col;
                    var rect=new Rect(110+col*cell,516+row*27,cell-4,24);
                    if(periodic && state.column==col)FieldUI.Fill(rect,FieldUI.Hex("D9DDCB"));
                    if(index<symbols.Length)ui.Text(rect,symbols[index].ToString(),18,NotebookInk,ui.Mono,false,TextAnchor.MiddleCenter);
                    FieldUI.Wire(new Vector2(rect.x,rect.yMax),new Vector2(rect.xMax,rect.yMax),FieldUI.Hex("CCBDA0"),.7f);
                }
            }
            if(DeskPaperButton(new Rect(110,634,38,26),"‹")){state.page=Math.Max(0,state.page-1);BenchChanged();}
            ui.Text(new Rect(162,640,530,23),"PAGE "+(state.page+1)+" / "+pages+(periodic?"  /  LETTERS ONLY; DIGITS DO NOT ADVANCE THE PERIOD":"  /  A–Z AND DIGITS"),13,PencilBlue,ui.Mono);
            if(DeskPaperButton(new Rect(932,634,38,26),"›")){state.page=Math.Min(pages-1,state.page+1);BenchChanged();}
        }
        private void OpenBenchPaper()
        {
            analystDesk=true;notebookMethod=CipherHandbook.Methods.Length;SetRoomFocus(RoomFocus.Analysis);
        }
        private void CopyBenchReading(string reading)
        {
            var sheet=notebook.Worksheet(selected.Id);
            if(sheet.attempts.Count>=12){benchNotice="Reuse a paper draft before copying another trial.";return;}
            sheet.NewDraft();sheet.Current.transcription=reading;DirtyNotebook();
            OpenBenchPaper();paperField="transcription";paperCaret=reading.Length;
        }
    }
}
