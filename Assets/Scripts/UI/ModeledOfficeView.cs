using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        [SerializeField] private ModeledOffice modeledRoom;
        public ModeledOffice ModeledRoom { get => modeledRoom; set => modeledRoom=value; }
        private EquipmentLayout equipment;
        private int carriedComputer=-1, carriedPlug=-1;
        private float officeYaw=-8;
        private OfficeInteractable officeHover;
        private int deskCaret;
        private bool selectDeskInput;
        private static readonly Vector3 LoosePlugRest=new Vector3(.72f,.055f,-.66f);

        private void ResetModeledOffice()
        {
            ResetSignalsRoom();
            equipment=new EquipmentLayout(Mission.Power);
            equipment.PowerChanged+=(index,powered)=>
            {
                if(DeskPowered(index==0)!=powered) FlipDeskPower(index==0);
            };
            carriedComputer=carriedPlug=-1; officeYaw=-8; deskCaret=0;selectDeskInput=false;
            InitOfficePresentation();
            InitializeComputerScreens();
            modeledRoom.view.transform.SetPositionAndRotation(modeledRoom.Seat,modeledRoom.SeatRotation(officeYaw));
            foreach(var pc in modeledRoom.computers)
            {
                pc.transform.SetPositionAndRotation(ComputerRest(pc.index),Quaternion.identity);
                SetComputerRaycast(pc,true);
                pc.loosePlug.gameObject.layer=0;
                pc.loosePlug.position=pc.transform.position+LoosePlugRest;
            }
            Notify("R-01 is in bay 1. Pick up its loose power plug, click the bay outlet, then flip its switch. Look left for the second computer.");
        }
        private Vector3 ComputerRest(int index) => equipment.Bay(index)>=0 ? modeledRoom.bays[equipment.Bay(index)].position : modeledRoom.storage[equipment.Storage(index)].position;
        private static void SetComputerRaycast(ModeledComputer computer,bool enabled)
        { foreach(var child in computer.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=enabled?0:2; }

        private void UpdateModeledOffice()
        {
            UpdateSignalsRoom();
            if(equipment==null)return;
            ReadModeledTerminalText();
            float dt=Time.unscaledDeltaTime;
            bool inspecting=(roomFocus!=RoomFocus.Room && !AtComputer) || (heldNotebook!=null && heldNotebook.Visible);
            bool aim=AtComputer && equipment.Powered(ReceiverSeat?0:1);
            if(!aim && !inspecting)
            {
                float direction=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
                // Edge looking is deliberate and bounded, like an operator turning in a chair.
                float edge=Input.mousePosition.x/Screen.width;
                if(edge<.065f)direction-=Mathf.Clamp01((.065f-edge)/.065f);
                if(edge>.935f)direction+=Mathf.Clamp01((edge-.935f)/.065f);
                direction=Mathf.Clamp(direction,-1,1);
                officeYaw=Mathf.Clamp(officeYaw+direction*dt*38,-61,61);
            }
            var camera=modeledRoom.view;
            Vector3 eye=modeledRoom.Seat;
            Quaternion rotation=modeledRoom.SeatRotation(officeYaw);
            float fov=64;
            if(aim)
            {
                var screen=modeledRoom.computers[ReceiverSeat?0:1].screenCenter;
                eye=screen.position+new Vector3(0,.015f,-.94f);
                rotation=Quaternion.Euler(.9f,0,0);fov=41;
            }
            float blend=1-Mathf.Exp(-dt*8);
            camera.transform.position=Vector3.Lerp(camera.transform.position,eye,blend);
            camera.transform.rotation=Quaternion.Slerp(camera.transform.rotation,rotation,blend);
            camera.fieldOfView=Mathf.Lerp(camera.fieldOfView,fov,blend);
            officeHover=null;
            if(!inspecting)
            {
                Physics.SyncTransforms();
                if(Physics.Raycast(camera.ScreenPointToRay(Input.mousePosition),out var hit,14,~(1<<2)))
                    officeHover=hit.collider.GetComponentInParent<OfficeInteractable>();
            }
            for(int i=0;i<modeledRoom.computers.Length;i++)
            {
                var pc=modeledRoom.computers[i];
                Vector3 target=ComputerRest(i);
                if(carriedComputer==i)
                {
                    if(officeHover!=null && officeHover.action==OfficeAction.Bay && equipment.Occupant(officeHover.index)<0)
                        target=modeledRoom.bays[officeHover.index].position+Vector3.up*.16f;
                    else target=camera.transform.position+camera.transform.forward*2.05f+camera.transform.right*.85f-Vector3.up*.67f;
                }
                pc.transform.position=Vector3.Lerp(pc.transform.position,target,blend);
                Quaternion carrying=carriedComputer==i?Quaternion.Euler(-3,Mathf.Clamp(officeYaw*.16f,-9,9),-3):Quaternion.identity;
                pc.transform.rotation=Quaternion.Slerp(pc.transform.rotation,carrying,blend);
                // Rest in front of the socket so its housing cannot hide the lead from the side bays.
                Vector3 plug=pc.transform.position+LoosePlugRest;
                if(equipment.Plugged(i))plug=modeledRoom.outlets[equipment.Bay(i)].position+new Vector3(0,0,-.12f);
                if(carriedPlug==i)
                {
                    var ray=camera.ScreenPointToRay(Input.mousePosition);
                    var plane=new Plane(Vector3.up,new Vector3(0,1.20f,0));
                    if(plane.Raycast(ray,out float distance))plug=ray.GetPoint(Mathf.Clamp(distance,.5f,7));
                }
                pc.loosePlug.position=Vector3.Lerp(pc.loosePlug.position,plug,1-Mathf.Exp(-dt*20));
                Vector3 start=pc.cableStart.position,end=pc.loosePlug.position;
                for(int p=0;p<pc.cable.positionCount;p++)
                {
                    float t=p/(float)(pc.cable.positionCount-1);
                    var point=Vector3.Lerp(start,end,t);
                    point.y-=Mathf.Sin(t*Mathf.PI)*.19f;
                    point.x+=Mathf.Sin(t*Mathf.PI)*.12f;
                    pc.cable.SetPosition(p,point);
                }
                bool power=equipment.Powered(i);
                int received=i==0?Mission.TunnelCaptures.Count:Mission.Captured.Count(p=>p.RelayRecorded);
                pc.SetSignal(i==0?Mission.ReceiverConnected:Mission.RelayEstablished,
                    i==0?Mission.ReceiverListening:Mission.Listening,received>displayedPacketCount[i]);
                displayedPacketCount[i]=received;
                pc.SetDisplay("",power,false);
                computerScreens[i].SetPowered(power);
            }
            if(!Mission.Paused)
            {
                if(Mission.ReceiverListening || Mission.Listening)
                {modeledRoom.reelA.Rotate(0,0,-dt*95);modeledRoom.reelB.Rotate(0,0,-dt*95);}
                float seconds=5*3600+52*60+Mission.Elapsed;
                modeledRoom.hourHand.localRotation=Quaternion.Euler(0,0,-seconds/43200*360);
                modeledRoom.minuteHand.localRotation=Quaternion.Euler(0,0,-seconds/3600*360);
                modeledRoom.secondHand.localRotation=Quaternion.Euler(0,0,-seconds/60*360);
            }
            UpdateOfficePresentation(dt);
            WriteOfficeProbe();
        }
        private string OfficeTerminalText(int index)
        {
            var desk=index==0?receiverDesk:transmitterDesk;
            if(!equipment.Powered(index))return "";
            string heading=index==0?"R-01 / PASSIVE RECEIVER":"T-02 / INTERFERENCE";
            if(desk.BootUntil>0 || desk.Desktop.App!=DesktopApp.Bash)return "";
            const int columns=DeskColumns,rows=DeskRows;
            var lines=desk.WrappedLines;
            if(desk.WrappedSource!=desk.Output)
            {
                desk.WrappedSource=desk.Output;lines.Clear();
                foreach(string raw in desk.Output.Replace("\r","").Split('\n'))
                {
                    string line=raw.Replace("\t","    ");
                    if(line.Length==0)lines.Add("");
                    for(int i=0;i<line.Length;i+=columns)lines.Add(line.Substring(i,Math.Min(columns,line.Length-i)));
                }
            }
            int last=Math.Max(0,lines.Count-rows);
            int first=Mathf.FloorToInt(Mathf.Clamp(desk.Scroll.y,0,last));
            string output=string.Join("\n",lines.Skip(first).Take(rows));
            int padding=Math.Max(0,rows-Math.Min(rows,lines.Count-first));
            output+=new string('\n',padding);
            string input=desk.Input;
            bool active=AtComputer && ReceiverSeat==(index==0);
            int caret=active?Mathf.Clamp(deskCaret,0,input.Length):input.Length;
            int start=Mathf.Max(0,caret-(columns-8));
            input=input.Substring(start,Math.Min(columns-8,input.Length-start));
            string cursor=active && ((int)(Time.realtimeSinceStartup*2)%2==0)?"_":" ";
            input=input.Insert(Mathf.Clamp(caret-start,0,input.Length),cursor);
            return heading+"\n"+new string('─',columns)+"\n"+output+"\n"+(index==0?"rx:~$ ":"tx:~$ ")+input;
        }
        private void UseOfficeObject(OfficeInteractable target)
        {
            int i=target.index;
            if(carriedComputer>=0)
            {
                string why="Select an empty bay or the equipment trolley.";
                bool placed=false;
                if(target.action==OfficeAction.Bay)placed=equipment.Place(carriedComputer,i,out why);
                else if(target.action==OfficeAction.Storage)placed=equipment.Store(carriedComputer,i,out why);
                if(placed)
                {
                    SetComputerRaycast(modeledRoom.computers[carriedComputer],true);
                    OfficeSfx(OfficeSound.SetDown,target.transform.position);
                    Notify(target.action==OfficeAction.Storage?"Computer returned to storage.":"Computer installed. Connect its loose plug to this bay's outlet.");
                    carriedComputer=-1;
                }
                else Notify(why);
                return;
            }
            if(carriedPlug>=0)
            {
                if(target.action==OfficeAction.Outlet)
                {
                    if(equipment.PlugIn(carriedPlug,i,out string why))
                    {modeledRoom.computers[carriedPlug].loosePlug.gameObject.layer=0;carriedPlug=-1;OfficeSfx(OfficeSound.Plug,target.transform.position);Notify("Power lead connected. Flip the computer's metal switch.");}
                    else Notify(why);
                }
                else Notify("Connect the plug to the outlet beside the same computer's bay. Right-click to put it down.");
                return;
            }
            switch(target.action)
            {
                case OfficeAction.Handle:
                    if(equipment.Plugged(i)){Notify("Unplug this computer before lifting it. Its cable is connected at the bay outlet.");return;}
                    carriedComputer=i;SetComputerRaycast(modeledRoom.computers[i],false);SetRoomFocus(RoomFocus.Room);
                    OfficeSfx(OfficeSound.Lift,target.transform.position);
                    Notify("Holding "+(i==0?"R-01":"T-02")+". Click an empty desk bay, or click a storage trolley. Right-click cancels.");break;
                case OfficeAction.Bay:Notify("Lift a computer by its top handle, then place it on this bay.");break;
                case OfficeAction.Storage:Notify("Lift a computer by its handle to install it. A carried computer can also be returned here.");break;
                case OfficeAction.Outlet:
                    int occupant=equipment.Occupant(i);
                    if(occupant>=0 && equipment.Plugged(occupant)){equipment.Unplug(occupant);Notify("Lead unplugged. This computer is safe to lift; the other computer is unchanged.");OfficeSfx(OfficeSound.Plug,target.transform.position);}
                    else Notify("Pick up the computer's loose black plug, then click this outlet.");break;
                case OfficeAction.Plug:
                    OfficeSfx(OfficeSound.Plug,target.transform.position);
                    if(equipment.Plugged(i)){equipment.Unplug(i);Notify("Power disconnected from this computer only.");}
                    else if(equipment.Bay(i)<0)Notify("Install this computer in a desk bay before connecting its plug.");
                    else {carriedPlug=i;modeledRoom.computers[i].loosePlug.gameObject.layer=2;Notify("Holding the power plug. Click the outlet beside this computer's bay.");}
                    break;
                case OfficeAction.PowerSwitch:
                    if(!equipment.FlipSwitch(i,out string reason))Notify(reason);else OfficeSfx(OfficeSound.Switch,target.transform.position);break;
                case OfficeAction.Screen:
                    if(equipment.Powered(i)){SetRoomFocus(i==0?RoomFocus.Receiver:RoomFocus.Transmitter);deskCaret=CurrentDesk.Input.Length;}
                    else Notify(equipment.Plugged(i)?"Flip the physical power switch to boot this computer.":"The computer has no power. Connect its plug to the bay outlet first.");break;
                case OfficeAction.Printer:OfficeSfx(OfficeSound.Paper,target.transform.position);SetRoomFocus(RoomFocus.Intercepts);break;
                case OfficeAction.Dispatch:OfficeSfx(OfficeSound.Paper,target.transform.position);SetRoomFocus(RoomFocus.Report);break;
                case OfficeAction.Cipher:SetRoomFocus(RoomFocus.Cipher);break;
                case OfficeAction.Manual:SetRoomFocus(RoomFocus.Manual);break;
                case OfficeAction.Analysis:SetRoomFocus(RoomFocus.Analysis);break;
                case OfficeAction.Map:SetRoomFocus(RoomFocus.Map);break;
                case OfficeAction.Fan:fanRunning=!fanRunning;OfficeSfx(OfficeSound.Switch,target.transform.position);break;
                case OfficeAction.Clock:Mission.Paused=!Mission.Paused;OfficeSfx(OfficeSound.Switch,target.transform.position);break;
                case OfficeAction.Lamp:lampsOn=!lampsOn;modeledRoom.deskLight.enabled=lampsOn;OfficeSfx(OfficeSound.Switch,target.transform.position);break;
            }
        }
        private void CancelOfficeCarry()
        {
            if(carriedComputer>=0)SetComputerRaycast(modeledRoom.computers[carriedComputer],true);
            if(carriedPlug>=0)modeledRoom.computers[carriedPlug].loosePlug.gameObject.layer=0;
            carriedComputer=carriedPlug=-1;
        }
        private string OfficeHint()
        {
            if(missionIntro)return "SESSION REPORT  /  Continuing automatically";
            if(roomFocus==RoomFocus.Analysis)return "CASE FILE  /  TURN INDEX TABS · PENCIL YOUR FINDINGS    ESC  Pause / return to desk";
            if(roomFocus!=RoomFocus.Room && !AtComputer)return "ESC  /  Pause menu · Resume or return to desk";
            if(carriedComputer>=0)return "HOLDING "+(carriedComputer==0?"R-01":"T-02")+"  /  CLICK AN EMPTY BAY OR STORAGE TROLLEY  /  RIGHT-CLICK CANCELS";
            if(carriedPlug>=0)return "POWER PLUG IN HAND  /  CLICK THE OUTLET OF THE COMPUTER'S BAY  /  RIGHT-CLICK CANCELS";
            if(Time.realtimeSinceStartup<toastUntil)return toast;
            if(officeHover!=null)
            {
                if(officeHover.action==OfficeAction.Handle)return equipment.Plugged(officeHover.index)?"CARRY HANDLE  /  UNPLUG BEFORE LIFTING":"CARRY HANDLE  /  LIFT AND MOVE THIS COMPUTER";
                if(officeHover.action==OfficeAction.Plug)return equipment.Plugged(officeHover.index)?"POWER LEAD  /  UNPLUG THIS COMPUTER":"LOOSE POWER PLUG  /  PICK UP";
                return officeHover.label;
            }
            return AtComputer?(CurrentDesk.Desktop.Locked?"PC DEDICATED  /  Power off to reset this attempt    ESC  Lean back":CurrentDesk.Desktop.App==DesktopApp.Bash?
                "ENTER  Execute    ↑ ↓  History    Mouse wheel  Scroll    ESC  Pause / desk":"CLICK  Open an app or use Start    ESC  Pause / desk"):
                "A / D OR SCREEN EDGES  Look left / right    CLICK  Touch equipment    F1  Manual    F2  Case file    ESC  Pause";
        }
        private void DrawModeledOffice()
        {
            float paperScale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            roomPointerInside=new Rect((Screen.width-1600*paperScale)/2,(Screen.height-900*paperScale)/2,
                1600*paperScale,900*paperScale).Contains(Input.mousePosition);
            DrawComputerDesktops();
            HandleModeledOfficePointer();
            HandleModeledOfficeKeys();
            Matrix4x4 canvas=GUI.matrix;
            if(roomFocus!=RoomFocus.Room && !AtComputer)
            {
                if(roundPixel==null)PrepareRoomAnimationArt();
                if(roomFocus!=RoomFocus.Analysis)FieldUI.Fill(new Rect(0,0,1600,900),new Color(.025f,.035f,.03f,.66f));
                DrawRoomPaper();
            }
            GUI.matrix=Matrix4x4.identity;
            DrawOfficePresentation();
            GUI.matrix=canvas;
        }
        private void HandleModeledOfficePointer()
        {
            if(trainingExpanded && WatchingTraining)return;
            var e=Event.current;
            if(heldNotebook!=null && heldNotebook.Visible && roomFocus==RoomFocus.Room && !analystDesk)
            {if(e.type==EventType.MouseDown)e.Use();return;}
            if(e.type!=EventType.MouseDown || (roomFocus!=RoomFocus.Room && !AtComputer))return;
            // Consume each actual pointer event once, including short clicks between rendered frames.
            Matrix4x4 canvas=GUI.matrix;
            GUI.matrix=Matrix4x4.identity;
            Vector2 point=e.mousePosition;
            GUI.matrix=canvas;
            if(e.button==1)CancelOfficeCarry();
            else if(e.button==0)
            {
                Physics.SyncTransforms();
                var ray=modeledRoom.view.ScreenPointToRay(new Vector3(point.x,Screen.height-point.y,0));
                if(HandleDesktopClick(ray)){e.Use();return;}
                if(Physics.Raycast(ray,out var hit,14,~(1<<2)))
                {
                    var target=hit.collider.GetComponentInParent<OfficeInteractable>();
                    if(target!=null)UseOfficeObject(target);
                }
            }
            e.Use();
        }
        private void HandleModeledOfficeKeys()
        {
            var e=Event.current;
            if(HandleReportDropdownKeys(e))return;
            if(e.type==EventType.ScrollWheel && AtComputer && CurrentDesk.Desktop.App==DesktopApp.Bash)
            {
                var desk=CurrentDesk;
                int lines=desk.Output.Split('\n').Sum(l=>Math.Max(1,(l.Length+DeskColumns-1)/DeskColumns));
                int last=Math.Max(0,lines-DeskRows);
                desk.Scroll.y=Mathf.Clamp(Mathf.Min(desk.Scroll.y,last)+(e.delta.y>0?3:-3),0,last);e.Use();return;
            }
            if(e.type!=EventType.KeyDown)return;
            if(e.keyCode==KeyCode.Escape)
            {if(trainingExpanded){trainingExpanded=false;e.Use();return;}if(benchEvidenceOpen || benchOperationsOpen){benchEvidenceOpen=benchOperationsOpen=false;e.Use();return;}CancelOfficeCarry();SetRoomFocus(RoomFocus.Room);e.Use();return;}
            if(e.keyCode==KeyCode.F2){SetRoomFocus(RoomFocus.Analysis);e.Use();return;}
            if(!AtComputer){HandleRoomKeys();return;}
            var d=CurrentDesk;
            if(!equipment.Powered(ReceiverSeat?0:1)||d.BootUntil>0)return;
            if(HandleTrainingKeys(e))return;
            if(d.Desktop.App!=DesktopApp.Bash){HandleNotebookEditorKeys(d,e);e.Use();return;}
            deskCaret=Mathf.Clamp(deskCaret,0,d.Input.Length);
            if(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter){_ = RunDeskCommand(d,ReceiverSeat);deskCaret=0;selectDeskInput=false;}
            else if(e.keyCode==KeyCode.UpArrow && d.History.Count>0){d.HistoryIndex=Math.Max(0,d.HistoryIndex-1);d.Input=d.History[d.HistoryIndex];deskCaret=d.Input.Length;}
            else if(e.keyCode==KeyCode.DownArrow){d.HistoryIndex=Math.Min(d.History.Count,d.HistoryIndex+1);d.Input=d.HistoryIndex==d.History.Count?"":d.History[d.HistoryIndex];deskCaret=d.Input.Length;}
            else if(e.control && e.keyCode==KeyCode.A)selectDeskInput=true;
            else if(e.control && e.keyCode==KeyCode.C){d.Input="";deskCaret=0;selectDeskInput=false;}
            else if(e.control && e.keyCode==KeyCode.V)
            {
                if(selectDeskInput){d.Input="";deskCaret=0;selectDeskInput=false;}
                string paste=GUIUtility.systemCopyBuffer.Replace("\r","").Replace("\n"," ");
                paste=paste.Substring(0,Math.Min(paste.Length,2000-d.Input.Length));d.Input=d.Input.Insert(deskCaret,paste);deskCaret+=paste.Length;
            }
            else if(e.keyCode==KeyCode.Backspace)
            {
                // Text input (including repeat/backspace) is consumed from the character stream.
            }
            else if(e.keyCode==KeyCode.Delete){if(deskCaret<d.Input.Length)d.Input=d.Input.Remove(deskCaret,1);}
            else if(e.keyCode==KeyCode.LeftArrow)deskCaret=Math.Max(0,deskCaret-1);
            else if(e.keyCode==KeyCode.RightArrow)deskCaret=Math.Min(d.Input.Length,deskCaret+1);
            else if(e.keyCode==KeyCode.Home)deskCaret=0;
            else if(e.keyCode==KeyCode.End)deskCaret=d.Input.Length;
            e.Use();
        }
        private void ReadModeledTerminalText()
        {
            if(!AtComputer || !equipment.Powered(ReceiverSeat?0:1) || CurrentDesk.BootUntil>0)return;
            if(CurrentDesk.Desktop.App==DesktopApp.Training)return;
            if(CurrentDesk.Desktop.App!=DesktopApp.Bash){ReadNotebookEditorText(CurrentDesk);return;}
            if(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)||Input.GetKey(KeyCode.LeftCommand)||Input.GetKey(KeyCode.RightCommand))return;
            var desk=CurrentDesk;
            deskCaret=Mathf.Clamp(deskCaret,0,desk.Input.Length);
            // Input.inputString is the translated text stream. Raw key-down characters can
            // precede the modifier update on Linux and corrupt capitals and shell operators.
            foreach(char character in Input.inputString)
            {
                modeledRoom.computers[ReceiverSeat?0:1].PressKey(character);
                OfficeSfx(OfficeSound.Key,modeledRoom.computers[ReceiverSeat?0:1].transform.position);
                if(character=='\b')
                {
                    if(selectDeskInput){desk.Input="";deskCaret=0;selectDeskInput=false;}
                    else if(deskCaret>0)desk.Input=desk.Input.Remove(--deskCaret,1);
                }
                else if(!char.IsControl(character) && desk.Input.Length<2000)
                {
                    if(selectDeskInput){desk.Input="";deskCaret=0;selectDeskInput=false;}
                    desk.Input=desk.Input.Insert(deskCaret,character.ToString());deskCaret++;
                }
            }
        }
        [Serializable] private sealed class OfficeTargetProbe { public string action;public int index;public float x,y;public bool visible; }
        [Serializable] private sealed class BookTargetProbe { public string action;public int index;public float x,y; }
        [Serializable] private sealed class DesktopTargetProbe { public string action;public int index;public float x,y;public bool enabled; }
        [Serializable] private sealed class OfficeProbe
        {
            public string focus,outcome,hover,receiverOutput,transmitterOutput;
            public string benchTool,benchAlphabet,benchOrder,benchReading;
            public string oracleResponse,oracleRecovered;
            public int oraclePosition,oracleQueries;
            public bool oracleValid,oracleInspector,oracleHistory;
            public string oracleRawResponse;
            public int oracleHistoryCount,oracleValidCount;
            public int benchPeriod,benchWidth,benchColumn;
            public string reportData,reportAction,reportDestination,reportTranscription;
            public bool reportReady,analysisDesk,analysisGuide,reviewingSessionReport;
            public int benchShift,benchWheelSteps;
            public string missionCipher;
            public string sessionReport;
            public float sessionContinueIn;
            public int pencilStrokes;
            public float receiverScriptElapsed,transmitterScriptElapsed;
            public int reportDropdown;
            public int sessionNumber,friendlyCities,capturedStrongholds;
            public string remaining;
            public string sessionState,lastSessionReason;
            public float sessionDuration;
            public bool missionBriefing,paused,pauseMenu,quitConfirmation;
            public string receiverInput,transmitterInput;
            public int selectedPacket,selectedPacketMission;
            public string verification;
            public MapPinProbe[] mapPins;
            public string mapSelected;
            public string[] mapAddresses;
            public int receiverBay,transmitterBay,carried,plugHeld,captured,held,envelopes;
            public bool tunnelTrusted;
            public bool receiverPlug,transmitterPlug,receiverPower,transmitterPower,listening,relay;
            public float yaw,elapsed;
            public OfficeTargetProbe[] targets;
            public BookTargetProbe[] bookTargets;
            public bool bookReady,bookTurning;
            public int bookMethod,bookPacket,paperMethod,paperDraftIndex,paperCursorPosition;
            public string bookInput;
            public float bookLift;
            public string receiverApp,transmitterApp;
            public bool trainingReady,trainingPlaying,trainingExpanded;
            public double trainingTime,trainingDuration;
            public float trainingSpeed;
            public bool trainingSpeaking,trainingMuted,trainingHolding;
            public int trainingWordsShown,trainingWordCount,trainingDialogue,trainingHolds;
            public float trainingSpeechTime,trainingSpeechSeconds;
            public double trainingFrameRate;
            public long trainingFrame;
            public string trainingVisibleLine;
            public int trainingChapter;
            public bool receiverLocked,transmitterLocked,receiverCrackComplete,transmitterCrackComplete;
            public int receiverCrackSteps,transmitterCrackSteps;
            public int powerUsed,powerAvailable;
            public bool proxyListening,receiverRunning,transmitterRunning;
            public int receiverPacketCount,transmitterPacketCount,receiverSnapshotCount,transmitterSnapshotCount,receiverPacketSelection;
            public string receiverNotice,transmitterNotice;
            public DesktopTargetProbe[] desktopTargets;
        }
        private void WriteOfficeProbe()
        {
            if(!inputProbe || Time.realtimeSinceStartup<nextProbe)return;
            nextProbe=Time.realtimeSinceStartup+.1f;
            var targets=modeledRoom.interactions.Select(t=>
            {
                var collider=t.GetComponent<BoxCollider>();Vector3 center=collider==null?t.transform.position:t.transform.TransformPoint(collider.center);
                Vector3 point=modeledRoom.view.WorldToScreenPoint(center);
                return new OfficeTargetProbe{action=t.action.ToString(),index=t.index,x=point.x,y=Screen.height-point.y,visible=point.z>0 && point.x>0 && point.x<Screen.width && point.y>55 && point.y<Screen.height};
            }).ToArray();
            var state=new OfficeProbe{focus=roomFocus.ToString(),outcome=Mission.Outcome.ToString(),hover=officeHover==null?"":officeHover.action+":"+officeHover.index,
                paused=Mission.Paused,pauseMenu=menuOpen,quitConfirmation=quitConfirmation,
                receiverInput=receiverDesk.Input,transmitterInput=transmitterDesk.Input,
                benchTool=Bench.tool,benchAlphabet=Bench.alphabet,benchOrder=Bench.order,
                benchPeriod=Bench.period,benchWidth=Bench.width,benchColumn=Bench.column,
                benchReading=Bench.TryReading(selected?.Ciphertext,out var instrumentReading,out _)?instrumentReading:"",
                oracleInspector=oracleInspectorOpen,oracleHistory=oracleHistoryOpen,oracleRawResponse=oracleRawResponse,
                oracleHistoryCount=selected==null?0:Mission.OracleHistory(selected.Id).Length,
                oracleValidCount=selected==null?0:Mission.OracleValidCount(selected.Id),
                oracleResponse=Bench.oracle?.response??"",oracleRecovered=Bench.oracle?.recovered??"",
                oraclePosition=Bench.oracle!=null && Bench.oracle.recovered.Length>0?Bench.oracle.Position:15,
                oracleQueries=selected==null?0:Mission.OracleQueries(selected.Id),oracleValid=Bench.oracle?.valid??false,
                benchWheelSteps=Bench.wheelSteps,missionCipher=Mission.CurrentCipher.ToString(),
                reportData=roomTime,reportAction=roomAction,reportDestination=roomTarget,reportDropdown=reportDropdown,
                reportTranscription=plaintext,reportReady=Mission.AssessReport(WrittenReport()).Accepted,analysisDesk=analystDesk,
                analysisGuide=analystGuide,benchShift=Bench.tool=="wheel"?Bench.WheelShift:Bench.TrialShift??-1,reviewingSessionReport=reviewingMissionResult,
                sessionReport=missionResult?.ReportText??"",sessionContinueIn=missionIntro?Mathf.Max(0,missionContinueAt-Time.realtimeSinceStartup):0,
                pencilStrokes=NotebookPacket==null?0:ActiveDrawing.strokes.Count,
                receiverScriptElapsed=receiverDesk.ScriptRun?.Elapsed??0,transmitterScriptElapsed=transmitterDesk.ScriptRun?.Elapsed??0,
                sessionNumber=Mission.SessionNumber,friendlyCities=Mission.FriendlyCities,capturedStrongholds=Mission.CapturedStrongholds,remaining=Mission.Remaining,
                sessionState=SessionTimerState,sessionDuration=Mission.SessionDuration,lastSessionReason=Mission.SessionHistory.LastOrDefault()?.Reason.ToString()??"",
                missionBriefing=missionIntro,selectedPacket=selected?.Id??-1,selectedPacketMission=selected?.SessionNumber??-1,
                verification=roomFocus==RoomFocus.Analysis&&PaperWorkbenchOpen&&NotebookPacket!=null?
                    PaperReadingStatus(NotebookPacket,PaperDraft.Reading(NotebookPacket.Ciphertext))?.Verdict.ToString()??"Unchecked":
                    roomFocus==RoomFocus.Report?Mission.VerifyOrderReading(plaintext).Verdict.ToString():
                    CurrentDesk?.Verification?.Verdict.ToString()??"Unchecked",
                mapPins=roomFocus==RoomFocus.Map?MapProbePins():new MapPinProbe[0],mapSelected=Mission.Sites[Mathf.Clamp(mapSite,0,Mission.Sites.Count-1)].Name,
                receiverBay=equipment.Bay(0),transmitterBay=equipment.Bay(1),carried=carriedComputer,plugHeld=carriedPlug,
                receiverPlug=equipment.Plugged(0),transmitterPlug=equipment.Plugged(1),receiverPower=equipment.Powered(0),transmitterPower=equipment.Powered(1),
                listening=Mission.ReceiverListening,relay=Mission.RelayEstablished,captured=Mission.Captured.Count,held=Mission.PendingPackets,yaw=officeYaw,elapsed=Mission.Elapsed,
                envelopes=Mission.TunnelCaptures.Count,tunnelTrusted=Mission.TunnelTrusted,
                receiverPacketCount=PacketFrames(receiverDesk,0).Length,transmitterPacketCount=PacketFrames(transmitterDesk,1).Length,
                receiverSnapshotCount=receiverDesk.PacketSnapshot?.Frames.Count??-1,transmitterSnapshotCount=transmitterDesk.PacketSnapshot?.Frames.Count??-1,
                receiverPacketSelection=receiverDesk.PacketSelection,
                receiverOutput=receiverDesk.Output,transmitterOutput=transmitterDesk.Output,targets=targets,
                mapAddresses=roomFocus==RoomFocus.Map?NetworkMap.Endpoints.Select(e=>e.Address).ToArray():new string[0],
                bookReady=roomFocus==RoomFocus.Analysis&&(analystDesk||heldNotebook!=null&&heldNotebook.Interactive),bookTurning=heldNotebook!=null&&heldNotebook.Turning,
                bookMethod=notebookMethod,bookPacket=notebookPacket,
                paperMethod=PaperWorkbenchOpen&&NotebookPacket!=null?(int)PaperDraft.method:-1,
                paperDraftIndex=PaperWorkbenchOpen&&NotebookPacket!=null?notebook.Worksheet(notebookPacket).active:-1,
                paperCursorPosition=paperCursor,bookInput=PaperWorkbenchOpen?paperField:notebookWriting?"notes":"",
                bookLift=heldNotebook==null?0:heldNotebook.Lift,bookTargets=NotebookProbeTargets(),
                receiverApp=receiverDesk.Desktop.App.ToString(),transmitterApp=transmitterDesk.Desktop.App.ToString(),
                trainingReady=CurrentDesk?.Training?.Ready??false,trainingPlaying=CurrentDesk?.Training?.Playing??false,
                trainingExpanded=trainingExpanded,
                trainingTime=CurrentDesk?.Training?.Time??0,trainingDuration=CurrentDesk?.Training?.Duration??0,
                trainingSpeed=CurrentDesk?.Training?.Speed??1,
                trainingSpeaking=CurrentDesk?.Training?.Speaking??false,trainingMuted=CurrentDesk?.Training?.Muted??false,
                trainingHolding=CurrentDesk?.Training?.HoldingForDialogue??false,trainingHolds=CurrentDesk?.Training?.DialogueHolds??0,
                trainingWordsShown=CurrentDesk?.Training?.WordsShown??0,trainingWordCount=CurrentDesk?.Training?.WordCount??0,
                trainingDialogue=CurrentDesk?.Training?.DialogueIndex??-1,trainingVisibleLine=CurrentDesk?.Training?.Dialogue??"",
                trainingSpeechTime=CurrentDesk?.Training?.SpeechTime??0,trainingSpeechSeconds=CurrentDesk?.Training?.SpeechSeconds??0,
                trainingFrameRate=CurrentDesk?.Training?.FrameRate??0,trainingFrame=CurrentDesk?.Training?.Frame??0,
                trainingChapter=CurrentDesk?.Training?.Chapter??0,
                receiverLocked=receiverDesk.Desktop.Locked,transmitterLocked=transmitterDesk.Desktop.Locked,
                receiverCrackSteps=receiverDesk.Desktop.Job?.Steps??0,transmitterCrackSteps=transmitterDesk.Desktop.Job?.Steps??0,
                receiverCrackComplete=receiverDesk.Desktop.Job?.Complete??false,transmitterCrackComplete=transmitterDesk.Desktop.Job?.Complete??false,
                powerUsed=Mission.Power.Used,powerAvailable=Mission.Power.Available,proxyListening=Mission.Listening,
                receiverRunning=receiverDesk.Running,transmitterRunning=transmitterDesk.Running,
                receiverNotice=receiverDesk.DesktopNotice,transmitterNotice=transmitterDesk.DesktopNotice,
                desktopTargets=DesktopProbeTargets()};
            File.WriteAllText(Path.Combine(Terminal.Workspace,"input-state.json"),JsonUtility.ToJson(state));
        }
        private DesktopTargetProbe[] DesktopProbeTargets()
        {
            var targets=new System.Collections.Generic.List<DesktopTargetProbe>();
            for(int index=0;index<2;index++)
            {
                if(computerScreens[index]==null||!equipment.Powered(index))continue;
                var desk=index==0?receiverDesk:transmitterDesk;
                foreach(var control in desk.Controls)
                {
                    Vector2 point=computerScreens[index].ScreenPoint(modeledRoom.view,control.Rect.center);
                    targets.Add(new DesktopTargetProbe{action=control.Action,index=index,x=point.x,y=point.y,enabled=control.Enabled});
                }
            }
            return targets.ToArray();
        }
        private BookTargetProbe[] NotebookProbeTargets()
        {
            if(analystDesk && roomFocus==RoomFocus.Analysis)return AnalystDeskProbeTargets();
            if(heldNotebook==null)return new BookTargetProbe[0];
            var list=new System.Collections.Generic.List<BookTargetProbe>();
            Action<string,int,Vector2> add=(action,index,point)=>
            {var p=heldNotebook.ScreenPoint(point);list.Add(new BookTargetProbe{action=action,index=index,x=p.x,y=p.y});};
            for(int i=0;i<=CipherHandbook.Methods.Length;i++)add("Tab",i,HeldAnalystBook.TabRect(i).center);
            if(PaperWorkbenchOpen)
            {
                for(int i=0;i<5;i++)add("PaperMethod",i,new Vector2(891+i*109,234));
                for(int i=0;i<24;i++)add("PaperGuess",i,new Vector2(210+i*22.5f,328));
                add("PaperKey",0,new Vector2(1000,297));add("PaperApply",0,new Vector2(1290,297));
                add("PaperPattern",0,new Vector2(930,363));add("PaperNotes",0,new Vector2(460,665));
                add("PaperWidthLess",0,new Vector2(856,443));add("PaperWidthMore",0,new Vector2(1046,443));
                if(NotebookPacket!=null)
                    for(int i=0;i<PaperDraft.width;i++)add("PaperColumn",i,new Vector2(840+(i+.5f)*540/PaperDraft.width,476));
                add("PaperGridNext",0,new Vector2(1365,443));add("PaperGridPrevious",0,new Vector2(1226,443));
                add("PaperCopy",0,new Vector2(518,234));add("PaperPriorDraft",0,new Vector2(220,234));
                add("PaperNextDraft",0,new Vector2(420,234));add("PaperRemove",0,new Vector2(670,234));
                add("PaperCheck",0,new Vector2(970,746));add("PaperAttach",0,new Vector2(1240,746));add("PaperScript",0,new Vector2(330,750));
                add("Previous",0,new Vector2(1306,185));add("Next",0,new Vector2(1361,185));
                return list.ToArray();
            }
            add("Unexamined",0,new Vector2(914,572));add("Possible",0,new Vector2(1090,572));add("RuledOut",0,new Vector2(1260,572));
            add("Notes",0,new Vector2(958,647));add("Previous",0,new Vector2(1310,187));add("Next",0,new Vector2(1360,187));
            add("Bench",0,new Vector2(1270,744));return list.ToArray();
        }
        private IEnumerator ModeledOfficeSmoke()
        {
            Application.runInBackground=true;
            string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Screenshots3D"));Directory.CreateDirectory(directory);
            yield return new WaitForSecondsRealtime(1);
            yield return CaptureFrame(directory,"00-modeled-office");
            SetRoomFocus(RoomFocus.Map);
            yield return CaptureFrame(directory,"00-network-address-map");
            SetRoomFocus(RoomFocus.Room);
            UseOfficeObject(modeledRoom.Find(OfficeAction.Handle,1));
            yield return new WaitForSecondsRealtime(.8f);
            yield return CaptureFrame(directory,"00a-placement-guides");
            CancelOfficeCarry();
            yield return new WaitForSecondsRealtime(.8f);
            equipment.PlugIn(0,0,out _);equipment.FlipSwitch(0,out _);
            yield return new WaitForSecondsRealtime(2.7f);
            receiverDesk.Desktop.Open(DesktopApp.Bash);
            DeskCommands.TryExecute("net connect 10.44.0.10",Mission,true,out _);DeskCommands.TryExecute("sniff",Mission,true,out _);Mission.Advance(14);
            yield return CaptureFrame(directory,"01-live-receiver");
            equipment.Place(1,1,out _);equipment.PlugIn(1,1,out _);equipment.FlipSwitch(1,out _);
            yield return new WaitForSecondsRealtime(2.7f);
            transmitterDesk.Desktop.Open(DesktopApp.Bash);
            DeskCommands.TryExecute("net connect 10.44.0.10",Mission,false,out _);
            DeskCommands.TryExecute("tunnel trust 10.44.0.10",Mission,false,out _);
            DeskCommands.TryExecute("tunnel trust 10.44.0.20",Mission,false,out _);
            DeskCommands.TryExecute("sniff stop",Mission,true,out _);
            DeskCommands.TryExecute("mitm 10.44.0.10 10.44.0.20",Mission,false,out _);Mission.Advance(45);
            SetRoomFocus(RoomFocus.Room);
            UseOfficeObject(modeledRoom.Find(OfficeAction.Analysis));
            yield return CaptureFrame(directory,"01a-lifting-field-guide");
            yield return new WaitUntil(()=>analystDesk);
            int bookPackets=Mission.Captured.Count;
            Mission.Advance(45);
            if(!Mission.Listening || Mission.Captured.Count<=bookPackets || Mission.Paused)
                throw new Exception("Reading the analyst book interrupted live reception");
            yield return CaptureFrame(directory,"01a-analyst-paper-desk");
            analystDesk=false;notebookMethod=0;
            yield return new WaitUntil(()=>heldNotebook.Interactive);
            yield return CaptureFrame(directory,"01a-analyst-field-book");
            TurnNotebook(1);
            yield return CaptureFrame(directory,"01b-curling-printed-page");
            yield return new WaitUntil(()=>heldNotebook.Interactive);
            yield return CaptureFrame(directory,"01c-held-vigenere-guide");
            SetRoomFocus(RoomFocus.Room);
            yield return CaptureFrame(directory,"01d-putting-guide-away");
            yield return new WaitUntil(()=>!heldNotebook.Visible);
            SetRoomFocus(RoomFocus.Transmitter);
            DeskCommands.TryExecute("mitm hold",Mission,false,out _);Mission.Advance(45);
            if(!Mission.Listening||Mission.PendingPackets==0)throw new Exception("Independent recording / interference failed");
            yield return CaptureFrame(directory,"02-live-interference");
            SetRoomFocus(RoomFocus.Room);
            yield return new WaitForSecondsRealtime(.8f);
            yield return CaptureFrame(directory,"02a-two-live-computers");
            Mission.SetListening(false);Mission.SetReceiverListening(true);
            equipment.Unplug(1);equipment.Store(1,out _);
            if(!Mission.ReceiverListening||equipment.Powered(1)||equipment.Bay(1)!=-1)throw new Exception("Unplug/removal disturbed other computer");
            equipment.Place(1,2,out _);
            yield return new WaitForSecondsRealtime(1);
            yield return CaptureFrame(directory,"03-relocated-computer");
            Mission.Paused=false;
            SetRoomFocus(RoomFocus.Receiver);
            yield return new WaitUntil(()=>!receiverDesk.Runtime.Busy);
            Mission.SetReceiverListening(false);
            receiverDesk.Runtime.SaveScript(TerminalRuntime.StarterScript.Replace("SHIFT = None","SHIFT = "+Mission.Shift));
            receiverDesk.Input="python3 scripts/crack.py";
            var run=RunDeskCommand(receiverDesk,true);yield return new WaitUntil(()=>run.IsCompleted);
            SetRoomFocus(RoomFocus.Report);roomTarget="Alder Bridge";roomAction="Attack";roomTime="0600";
            yield return CaptureFrame(directory,"07-report-dropdowns");
            SubmitRoomReport();
            if(Mission.SessionNumber!=2 || Mission.FriendlyCities!=12)throw new Exception("Modeled office report did not protect the city and advance the session");
            yield return CaptureFrame(directory,"04-command-reply");
            File.WriteAllText(Path.Combine(directory,"smoke-result.txt"),"PASS\nModeled room, placement, power, independent listening, interference, removal, relocation, real Bash/Python, manual shift, stamped report and next campaign session.\n");
            Debug.Log("CODEBREAKER_3D_SMOKE_OK");Application.Quit(0);
        }
    }
}
