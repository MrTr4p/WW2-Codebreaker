using System;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private const int PacketPageSize = 9;
        private CapturedFrame[] PacketFrames(DeskSession desk, int index) =>
            (desk.PacketSnapshot?.Frames ?? Mission.CaptureHistory).Where(f => f.Passive == (index == 0)).ToArray();

        private void DrawPacketCapture(BookPrintCanvas canvas, DeskSession desk, int index)
        {
            bool passive = index == 0;
            bool recording = passive ? Mission.ReceiverListening : Mission.Listening;
            if (passive)
            {
                DesktopText(canvas,new Rect(57,106,190,35),"Listen to host:",24);
                for (int i = 0; i < NetworkMap.Hosts.Count; i++)
                {
                    var host = NetworkMap.Hosts[i];
                    DesktopButton(canvas,desk,new Rect(248+i*258,99,248,47),host.Address,"ListenHost:"+host.Address);
                }
            }
            else DesktopText(canvas,new Rect(57,106,1460,35),"Trusted proxy: "+NetworkMap.Route(Mission.TunedChannel)+" / use Bash to choose and authorize peers",23);
            DesktopButton(canvas,desk,new Rect(57,160,227,48),recording?"Stop recording":"Start recording","CaptureToggle");
            DesktopButton(canvas,desk,new Rect(298,160,252,48),"Save snapshot","CaptureSnapshot");
            DesktopButton(canvas,desk,new Rect(564,160,222,48),"Return to live","CaptureLive",desk.PacketSnapshot!=null);
            string mode = desk.PacketSnapshot == null ? "LIVE VIEW" : "SNAPSHOT @ "+desk.PacketSnapshot.TakenAt.ToString("0.0")+"s";
            DesktopText(canvas,new Rect(810,171,720,38),mode+" / RECORDER "+(recording?"ON":"OFF"),23,recording?FieldUI.Hex("17623D"):DesktopBlue,true);
            DesktopFill(canvas,new Rect(54,224,1490,371),Color.white);
            DesktopFill(canvas,new Rect(54,224,1490,36),FieldUI.Hex("D9DFDF"));
            float[] columns={66,180,370,690,1010};
            string[] headings={"NO.","TIME (s)","SOURCE","DESTINATION","LAYER"};
            for(int column=0;column<columns.Length;column++)
                DesktopText(canvas,new Rect(columns[column],231,column==0?100:300,30),headings[column],22,null,true);
            var frames = PacketFrames(desk,index);
            int pages = Math.Max(1,(frames.Length+PacketPageSize-1)/PacketPageSize);
            if (desk.PacketFollow && desk.PacketSnapshot == null) desk.PacketPage=pages-1;
            desk.PacketPage = Mathf.Clamp(desk.PacketPage,0,pages-1);
            for (int row = 0; row < PacketPageSize; row++)
            {
                int at = desk.PacketPage*PacketPageSize+row;
                if (at >= frames.Length) break;
                var frame = frames[at];
                var rect = new Rect(57,263+row*36,1482,35);
                if (desk.PacketSelection == at) DesktopFill(canvas,rect,FieldUI.Hex("BBD5EA"));
                string[] cells={frame.Id.ToString("0000"),frame.SentAt.ToString("0000.0"),frame.Source,frame.Destination,frame.Layer};
                for(int column=0;column<columns.Length;column++)
                    DesktopText(canvas,new Rect(columns[column],rect.y+4,column==0?100:300,31),cells[column],22,null,true);
                desk.Controls.Add(new DesktopControl { Rect=rect,Action="CaptureRow:"+at,Enabled=true });
            }
            DesktopButton(canvas,desk,new Rect(57,604,170,44),"‹ Previous","CapturePrevious",desk.PacketPage>0);
            DesktopButton(canvas,desk,new Rect(241,604,170,44),"Next ›","CaptureNext",desk.PacketPage<pages-1);
            DesktopButton(canvas,desk,new Rect(425,604,170,44),"Latest","CaptureLatest");
            DesktopText(canvas,new Rect(620,614,900,33),frames.Length+" packets / page "+(desk.PacketPage+1)+" of "+pages+" / "+
                (passive?(Mission.ReceiverAddress??NetworkMap.Route(Mission.ReceiverChannel)):"inner cipher"),22,null,true);
            var selectedFrame = desk.PacketSelection>=0 && desk.PacketSelection<frames.Length ? frames[desk.PacketSelection] : null;
            string detail = selectedFrame == null ? "Select a packet to inspect its recorded time, endpoints and contents." :
                "SESSION "+selectedFrame.SessionNumber+" / "+selectedFrame.Summary+"\n"+
                (selectedFrame.Payload??"Encrypted tunnel envelope. Passive listening does not expose its inner message.");
            DesktopBevel(canvas,new Rect(54,660,1490,99),true);
            DesktopText(canvas,new Rect(66,670,1464,82),detail,21,null,true,true);
            DesktopText(canvas,new Rect(57,778,1480,32),desk.DesktopNotice.Length>0?desk.DesktopNotice:
                "Snapshots freeze this view. Hosts keep talking; recording can continue while you inspect a packet.",23);
        }

        private bool UsePacketControl(DeskSession desk, int index, string action)
        {
            if (action.StartsWith("ListenHost:"))
            {
                DeskCommands.TryExecute("net connect "+action.Substring(11),Mission,true,out desk.DesktopNotice);
                desk.PacketSnapshot=null;desk.PacketPage=0;desk.PacketSelection=-1;
                desk.PacketFollow=true;
                return true;
            }
            if (!action.StartsWith("Capture")) return false;
            if (action == "CaptureToggle")
            {
                bool recording = index==0?Mission.ReceiverListening:Mission.Listening;
                DeskCommands.TryExecute(recording?"sniff stop":"sniff",Mission,index==0,out desk.DesktopNotice);
            }
            else if (action == "CaptureSnapshot")
            {
                desk.PacketSnapshot=Mission.TakeSnapshot(index==0);
                desk.PacketFollow=false;
                desk.DesktopNotice="Saved captures/"+desk.PacketSnapshot.FileName+". Network traffic continues.";
            }
            else if (action == "CaptureLive") { desk.PacketSnapshot=null;desk.PacketFollow=true;desk.DesktopNotice="Live view follows incoming packets."; }
            else if (action == "CapturePrevious") { desk.PacketFollow=false;desk.PacketPage--; }
            else if (action == "CaptureNext") { desk.PacketFollow=false;desk.PacketPage++; }
            else if (action == "CaptureLatest") { desk.PacketFollow=true;desk.PacketPage=Math.Max(0,(PacketFrames(desk,index).Length-1)/PacketPageSize); }
            else if (action.StartsWith("CaptureRow:") && int.TryParse(action.Substring(11),out int row)) { desk.PacketSelection=row;desk.PacketFollow=false; }
            return true;
        }
    }
}
