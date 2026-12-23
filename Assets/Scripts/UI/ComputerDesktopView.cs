using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private sealed class DesktopControl
        {
            public string Action;
            public Rect Rect;
            public bool Enabled;
        }
        private readonly ComputerScreen[] computerScreens = new ComputerScreen[2];
        private const int DeskColumns=90, DeskRows=17;
        private static readonly Color DesktopFace=FieldUI.Hex("C0C0C0"),DesktopDark=FieldUI.Hex("808080"),DesktopBlue=FieldUI.Hex("000080");
        private static readonly Rect DesktopClose=new Rect(1493,37,57,44);
        private bool PrintingDesktop => Event.current.type==EventType.Repaint;

        private void InitializeComputerScreens()
        {
            for(int i=0;i<2;i++)
            {
                var screen=modeledRoom.computers[i].screenCenter;
                computerScreens[i]=screen.GetComponent<ComputerScreen>();
                if(computerScreens[i]==null)
                { computerScreens[i]=screen.gameObject.AddComponent<ComputerScreen>();computerScreens[i].Initialize(i); }
                computerScreens[i].SetPowered(false);
            }
        }
        private void DesktopFill(BookPrintCanvas canvas,Rect rect,Color color)
        { if(PrintingDesktop)canvas.Fill(rect,color); }
        private void DesktopText(BookPrintCanvas canvas,Rect rect,string value,int size=26,Color? color=null,bool mono=false,bool wrap=false)
        { if(PrintingDesktop)canvas.Text(rect,value,size,color??Color.black,mono?ui.Mono:ui.Sans,wrap,TextAnchor.UpperLeft); }
        private void DesktopBevel(BookPrintCanvas canvas,Rect rect,bool inset=false)
        {
            DesktopFill(canvas,rect,DesktopFace);
            DesktopFill(canvas,new Rect(rect.x,rect.y,rect.width,3),inset?DesktopDark:Color.white);
            DesktopFill(canvas,new Rect(rect.x,rect.y,3,rect.height),inset?DesktopDark:Color.white);
            DesktopFill(canvas,new Rect(rect.x,rect.yMax-3,rect.width,3),inset?Color.white:Color.black);
            DesktopFill(canvas,new Rect(rect.xMax-3,rect.y,3,rect.height),inset?Color.white:Color.black);
        }
        private void DesktopButton(BookPrintCanvas canvas,DeskSession desk,Rect rect,string label,string action,bool enabled=true)
        {
            DesktopBevel(canvas,rect);
            DesktopText(canvas,new Rect(rect.x+14,rect.y+9,rect.width-22,rect.height-10),label,25,enabled?Color.black:DesktopDark);
            desk.Controls.Add(new DesktopControl{Rect=rect,Action=action,Enabled=enabled});
        }
        private void DrawComputerDesktops()
        {
            for(int i=0;i<2;i++)
            {
                var desk=i==0?receiverDesk:transmitterDesk;
                desk.Controls.Clear();
                if(!equipment.Powered(i))continue;
                var canvas=computerScreens[i].Canvas;
                if(PrintingDesktop)canvas.Begin();
                DesktopFill(canvas,new Rect(0,0,1600,900),FieldUI.Hex("008080"));
                if(desk.BootUntil>0)
                {
                    DesktopBevel(canvas,new Rect(410,290,780,270));
                    DesktopFill(canvas,new Rect(418,298,764,48),DesktopBlue);
                    DesktopText(canvas,new Rect(440,306,720,40),"CODEBREAKER WORKSTATION",28,Color.white);
                    DesktopText(canvas,new Rect(455,385,700,70),"Starting desktop...",34);
                    DesktopBevel(canvas,new Rect(455,471,690,38),true);
                    float progress=1-Mathf.Clamp01((desk.BootUntil-Time.realtimeSinceStartup)/2.1f);
                    DesktopFill(canvas,new Rect(461,477,678*progress,26),DesktopBlue);
                }
                else
                {
                    if(desk.Desktop.App==DesktopApp.Desktop)DrawDesktopHome(canvas,desk,i);
                    else DrawDesktopApp(canvas,desk,i);
                    DesktopBevel(canvas,new Rect(0,838,1600,62));
                    DesktopButton(canvas,desk,new Rect(10,846,165,45),"▦  Start","Menu",!desk.Desktop.Locked);
                    DesktopBevel(canvas,new Rect(198,846,900,45),true);
                    DesktopText(canvas,new Rect(216,851,880,43),Mission.Power.Status+"   |   Cities "+Mission.FriendlyCities+"/12   Strongholds "+Mission.CapturedStrongholds+"/4",22);
                    DesktopBevel(canvas,new Rect(1120,846,470,45),true);
                    DesktopText(canvas,new Rect(1140,854,440,37),"SESSION "+Mission.SessionNumber+"   "+Mission.Remaining+" LEFT",24,null,true);
                    if(desk.DesktopMenu&&!desk.Desktop.Locked)
                    {
                        DesktopBevel(canvas,new Rect(10,511,385,324));
                        DesktopButton(canvas,desk,new Rect(22,524,360,64),"Training Film","Training");
                        DesktopButton(canvas,desk,new Rect(22,599,360,64),"Packet Capture","Packets");
                        DesktopButton(canvas,desk,new Rect(22,674,360,64),"Python Editor","Scripts");
                        DesktopButton(canvas,desk,new Rect(22,749,360,64),"Bash Terminal","Bash");
                    }
                }
                if(PrintingDesktop)canvas.End();
            }
        }
        private static string DesktopAppName(DesktopApp app) => app==DesktopApp.Training?"Training Film / Your First Dispatch":app==DesktopApp.Scripts?"Python Editor":app==DesktopApp.Packets?"Packet Capture":"Bash Terminal";
        private void DrawDesktopHome(BookPrintCanvas canvas,DeskSession desk,int index)
        {
            string[] labels={"Python Editor","Bash Terminal","Packet Capture","Training Film"};
            string[] actions={"Scripts","Bash","Packets","Training"};
            for(int i=0;i<labels.Length;i++)
            {
                float y=36+i*176;
                DesktopBevel(canvas,new Rect(98,y,100,83));
                DesktopFill(canvas,new Rect(106,y+8,84,58),i==1?Color.black:DesktopBlue);
                DesktopText(canvas,new Rect(112,y+19,82,45),i==0?".py":i==1?">_":i==2?"IP":"PLAY",24,i==1?FieldUI.Hex("A6DEA1"):Color.white,true);
                DesktopFill(canvas,new Rect(128,y+85,42,7),DesktopDark);
                DesktopText(canvas,new Rect(37,y+106,270,40),labels[i],28,Color.white);
                desk.Controls.Add(new DesktopControl{Rect=new Rect(30,y-10,285,166),Action=actions[i],Enabled=true});
            }
            DesktopText(canvas,new Rect(690,475,850,170),"CODEBREAKER\nWORKSTATION",56,new Color(.72f,.88f,.85f,.6f));
            DesktopButton(canvas,desk,new Rect(690,355,740,68),"New operator? Watch the Training Film","Training");
            DesktopText(canvas,new Rect(690,105,820,190),"SESSION "+Mission.SessionNumber+" / LISTENING LEAD\n"+
                Mission.SessionSender.Label+"\nOpen Bash and type briefing for capture steps.",25,Color.white,false,true);
            DesktopText(canvas,new Rect(690,675,850,80),(index==0?"R-01 / PASSIVE RECEIVER":"T-02 / INTERFERENCE")+"\nPC 1 · Listening 7 · Python 5 · Proxy 1",25,Color.white);
            DesktopText(canvas,new Rect(37,765,1500,45),"Analyze on paper. Edit SHIFT or KEYWORD in Python Editor. Every Python run takes 30 seconds and 5 power.",25,Color.white);
        }
        private void DrawDesktopApp(BookPrintCanvas canvas,DeskSession desk,int index)
        {
            var app=desk.Desktop.App;
            DesktopBevel(canvas,new Rect(30,26,1540,790));
            DesktopFill(canvas,new Rect(38,34,1524,52),DesktopBlue);
            DesktopText(canvas,new Rect(55,41,1380,44),DesktopAppName(app)+(desk.Desktop.Locked?" — dedicated session":""),30,Color.white);
            DesktopButton(canvas,desk,DesktopClose,"×","Close",true);
            if(app==DesktopApp.Training){DrawTrainingFilm(canvas,desk);return;}
            if(app==DesktopApp.Packets){DrawPacketCapture(canvas,desk,index);return;}
            if(app==DesktopApp.Scripts){DrawPythonNotebook(canvas,desk);return;}
            if(app==DesktopApp.Bash)
            {
                DesktopFill(canvas,new Rect(44,94,1512,671),FieldUI.Hex("0B1713"));
                DesktopText(canvas,new Rect(60,104,1480,658),OfficeTerminalText(index),22,ReceiverGreen,true);
                DesktopText(canvas,new Rect(55,778,1490,34),desk.Running?"Command running · 5 power in use":"Bash/Python uses 5 power while running. Type power for load / help for commands.",24);
                return;
            }
        }
        private bool HandleDesktopClick(Ray ray)
        {
            if(!AtComputer)return false;
            int index=ReceiverSeat?0:1;
            if(!equipment.Powered(index)||!computerScreens[index].Point(ray,out var point))return false;
            var desk=CurrentDesk;
            if(desk.BootUntil>0)return true;
            var control=desk.Controls.LastOrDefault(c=>c.Rect.Contains(point));
            if(control!=null&&control.Enabled)
            {
                UseDesktopControl(desk,index,control.Action);
                if(control.Action=="TrainingSeek" && desk.Training!=null)
                    desk.Training.Seek(Mathf.InverseLerp(TrainingSeekBar.x,TrainingSeekBar.xMax,point.x)*desk.Training.Duration);
                if(control.Action=="Editor")
                {
                    var lines=desk.Script.Split('\n');
                    int row=Mathf.Clamp(desk.EditorTop+Mathf.FloorToInt((point.y-169)/26),0,lines.Length-1);
                    desk.EditorCaret=lines.Take(row).Sum(line=>line.Length+1)+Mathf.Clamp(Mathf.RoundToInt((point.x-120)/12.6f),0,lines[row].Length);
                    desk.EditorSelectAll=false;
                }
            }
            return true;
        }
        private void UseDesktopControl(DeskSession desk,int index,string action)
        {
            if(action!="Training" && UseTrainingControl(desk,action))return;
            if(UsePacketControl(desk,index,action))return;
            if(UseNotebookControl(desk,index,action))return;
            if(action=="Menu") { desk.DesktopMenu=!desk.DesktopMenu;return; }
            if(action=="Close")
            { if(desk.Desktop.Open(DesktopApp.Desktop))desk.DesktopMenu=false;return; }
            if(action=="Scripts" || action=="Bash" || action=="Packets" || action=="Training")
            {
                desk.Desktop.Open(action=="Training"?DesktopApp.Training:action=="Scripts"?DesktopApp.Scripts:action=="Packets"?DesktopApp.Packets:DesktopApp.Bash);
                desk.DesktopMenu=false;desk.DesktopNotice="";desk.EditingKey=false;
                if(action=="Scripts")desk.EditorCaret=Math.Min(desk.EditorCaret,desk.Script.Length);
            }
        }
    }
}
