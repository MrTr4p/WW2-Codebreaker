using System;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private bool oracleInspectorOpen,oracleHistoryOpen,oracleHistoryValidOnly;
        private string oracleRaw="",oracleRawResponse="No experiment sent.";
        private Vector2 oracleBlockScroll,oracleHistoryScroll;
        private void DrawOracleInspector()
        {
            var attack=Bench.oracle;
            FieldUI.Fill(new Rect(0,0,1600,900),new Color(0,0,0,.65f));
            DeskSheet(new Rect(120,100,1360,700),FieldUI.Hex("F1E9D5"));
            ui.Text(new Rect(155,125,1200,38),"CBC LAB / IV, BLOCKS AND BYTE EDITOR",27,NotebookInk,ui.Mono);
            ui.Text(new Rect(155,172,1250,48),"Each row is 16 bytes. C0 is the public IV. To investigate Cn, forge C(n−1); the endpoint treats Cn as the final block.",19,NotebookInk,ui.Serif,true);
            var blocks=AesCipher.OracleBlocks(attack.source);
            oracleBlockScroll=GUI.BeginScrollView(new Rect(155,228,1285,220),oracleBlockScroll,new Rect(0,0,1245,45+blocks.Length*31));
            ui.Text(new Rect(0,0,155,28),"BYTE INDEX",18,PencilBlue,ui.Mono);
            ui.Text(new Rect(160,0,1050,28),string.Join(" ",Enumerable.Range(0,16).Select(p=>p.ToString("D2"))),19,PencilBlue,ui.Mono);
            for(int n=0;n<blocks.Length;n++)
            {
                ui.Text(new Rect(0,36+n*31,155,28),n==0?"C0 / IV":"C"+n+(n==attack.block?" / TARGET":""),18,PencilBlue,ui.Mono);
                ui.Text(new Rect(160,36+n*31,1070,28),string.Join(" ",blocks[n].Select(b=>b.ToString("x2"))),19,NotebookInk,ui.Mono);
            }
            GUI.EndScrollView();
            ui.Text(new Rect(155,466,1260,28),"FORGED C"+(attack.block-1)+" / edit any byte; raw experiments never retain an unconfirmed guess",18,NotebookInk,ui.Mono);
            byte[] original=blocks[attack.block-1];
            string[] fields=oracleRaw.Split(' ');
            if(fields.Length!=16)fields=original.Select(b=>b.ToString("x2")).ToArray();
            for(int n=0;n<16;n++)
            {
                float x=160+n*79;
                ui.Text(new Rect(x,502,69,24),n.ToString("D2"),16,PencilBlue,ui.Mono);
                fields[n]=BenchText(new Rect(x,530,62,34),fields[n],"oracle-raw-"+n,2);
            }
            oracleRaw=string.Join(" ",fields);
            if(DeskPaperButton(new Rect(155,587,305,36),"Send edited previous block"))
            {
                try
                {
                    var bytes=AesCipher.ParseHex(oracleRaw);
                    if(bytes.Length!=16)throw new ArgumentException("Fill every cell with one hex byte.");
                    bool valid=OracleBenchQuery(AesCipher.Hex(blocks[attack.block]),new[]{AesCipher.Hex(bytes)})[0];
                    oracleRawResponse=valid?"VALID PADDING":"INVALID PADDING";
                }
                catch(ArgumentException ex){oracleRawResponse=ex.Message;}
            }
            if(DeskPaperButton(new Rect(480,587,280,36),"Load current guess probe"))
            {
                try{oracleRaw=string.Join(" ",attack.Probe().Select(b=>b.ToString("x2")));}
                catch(ArgumentException ex){oracleRawResponse=ex.Message;}
            }
            if(DeskPaperButton(new Rect(780,587,220,36),"Restore original"))oracleRaw=string.Join(" ",original.Select(b=>b.ToString("x2")));
            ui.Text(new Rect(155,646,1260,50),oracleRawResponse+"\nP = AES-decrypt(Cn) XOR C(n−1). Compare responses in Probe history; AES and its key stay inside the game.",18,PencilBlue,ui.Mono,true);
            if(DeskPaperButton(new Rect(1100,733,300,36),"Return to byte recovery"))oracleInspectorOpen=false;
        }
        private void DrawOracleHistory()
        {
            FieldUI.Fill(new Rect(0,0,1600,900),new Color(0,0,0,.65f));
            DeskSheet(new Rect(120,100,1360,700),FieldUI.Hex("F1E9D5"));
            int total=Mission.OracleQueries(selected.Id),valid=Mission.OracleValidCount(selected.Id);
            ui.Text(new Rect(155,125,1240,38),"PROBE HISTORY / INTERCEPT "+selected.Id,27,NotebookInk,ui.Mono);
            ui.Text(new Rect(155,175,1260,55),total+" probes / "+valid+" valid / "+(total-valid)+" invalid / "+(total/512f).ToString("F2")+" mission seconds\nLatest 256 experiments, including Python and confirmation probes. The endpoint supplies padding validity only.",18,PencilBlue,ui.Mono,true);
            if(DeskPaperButton(new Rect(155,245,300,34),oracleHistoryValidOnly?"Show all responses":"Filter: valid responses"))oracleHistoryValidOnly=!oracleHistoryValidOnly;
            var history=Mission.OracleHistory(selected.Id).Reverse().Where(row=>!oracleHistoryValidOnly || row.Valid).ToArray();
            var blocks=AesCipher.OracleBlocks(selected.Ciphertext);
            oracleHistoryScroll=GUI.BeginScrollView(new Rect(155,297,1280,410),oracleHistoryScroll,new Rect(0,0,1240,Math.Max(390,history.Length*54)));
            for(int i=0;i<history.Length;i++)
            {
                var row=history[i];int block=Array.FindIndex(blocks,b=>AesCipher.Hex(b)==row.Target);
                ui.Text(new Rect(0,i*54,1230,50),"#"+row.Number+"  C"+block+"  "+(row.Valid?"VALID PADDING":"INVALID PADDING")+"\nprevious: "+row.Previous,17,row.Valid?PencilBlue:NotebookInk,ui.Mono,true);
            }
            GUI.EndScrollView();
            if(DeskPaperButton(new Rect(1100,733,300,36),"Return to byte recovery"))oracleHistoryOpen=false;
        }
    }
}
