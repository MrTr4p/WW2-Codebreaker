using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        [SerializeField] private SignalsRoomWorld signalsRoom;
        public SignalsRoomWorld SignalsRoom { get => signalsRoom; set => signalsRoom = value; }
        private enum RoomFocus { Room, Receiver, Transmitter, Cipher, Intercepts, Manual, Report, Map, Analysis }
        private sealed class DeskSession
        {
            public TerminalRuntime Runtime;
            public string Output = "", Input = "";
            public readonly List<string> History = new List<string>();
            public int HistoryIndex, Generation;
            public float BootUntil;
            public bool Running, FocusInput;
            public ScriptRun ScriptRun;
            public string ScriptFile = "crack.py";
            public readonly Dictionary<string,string> ScriptDrafts = new Dictionary<string,string>();
            public Vector2 Scroll;
            public string WrappedSource;
            public readonly List<string> WrappedLines = new List<string>();
            public ComputerDesktop Desktop;
            public TrainingFilm Training;
            public readonly List<DesktopControl> Controls = new List<DesktopControl>();
            public int PacketIndex, CandidateIndex;
            public bool DesktopMenu;
            public ReadingAssessment Verification;
            public string DesktopNotice = "", TrialKey = "", Script = TerminalRuntime.StarterScript;
            public bool EditingKey, EditorSelectAll;
            public int EditorCaret, EditorTop;
            public CaptureSnapshot PacketSnapshot;
            public int PacketPage, PacketSelection = -1;
            public bool PacketFollow = true;
        }
        private DeskSession receiverDesk, transmitterDesk;
        private RoomFocus roomFocus;
        private float roomZoom = 1, reelAngle, fanAngle, paperFeed, stampAt = -10;
        private Vector2 roomCenter = new Vector2(800,450);
        private bool fanRunning = true, lampsOn = true, roomPointerInside;
        private Texture2D roundPixel, reelLeftArt, reelRightArt, fanArt;
        private string hoverObject, roomTarget = "", roomAction = "", roomTime = "";
        private int interceptIndex;
        private static readonly Color DeskInk = FieldUI.Hex("39301E"), DeskPaper = FieldUI.Hex("E5D3A4");
        private static readonly Color ReceiverGreen = FieldUI.Hex("A6DEA1"), TransmitterAmber = FieldUI.Hex("EDC57C");
        private bool AtComputer => roomFocus == RoomFocus.Receiver || roomFocus == RoomFocus.Transmitter;
        private bool ReceiverSeat => roomFocus == RoomFocus.Receiver;
        private DeskSession CurrentDesk => ReceiverSeat ? receiverDesk : transmitterDesk;
        private bool DeskPowered(bool receiver) => receiver ? Mission.ReceiverPowered : Mission.Powered;

        private void ResetSignalsRoom()
        {
            receiverDesk?.Runtime?.Dispose();
            // The previous transmitter is the previous Terminal, already disposed by StartMission.
            receiverDesk = new DeskSession { Runtime = new TerminalRuntime(Terminal.Workspace, false), Desktop = new ComputerDesktop(Mission.Power, 0) };
            transmitterDesk = new DeskSession { Runtime = Terminal, Desktop = new ComputerDesktop(Mission.Power, 1) };
            if(Mission.CurrentCipher==OperationCipher.Aes)
            {
                receiverDesk.ScriptFile=transmitterDesk.ScriptFile="aes.py";
                receiverDesk.Script=transmitterDesk.Script=CipherPython.AesTemplate;
            }
            _ = receiverDesk.Runtime.ProbeAsync();
            roomFocus = RoomFocus.Room;
            roomZoom = 1; roomCenter = new Vector2(800,450);
            roomTarget = roomAction = roomTime = "";
            CloseReportDropdown();
            interceptIndex = 0; paperFeed = 0; assessment = "";
            ResetCipherNotebook();
            if (Mission.Powered) Mission.TogglePower();
            File.WriteAllText(Path.Combine(Terminal.Workspace, "briefing.txt"),
                "OPERATION CODEBREAKER / 0552\nTEN CIPHER METHODS / AES MODERN TRAINING: choose an all-methods campaign or one method from the cipher bench. Field evidence supplies clues for each session; use evidence in Bash or the bench's Field evidence button.\nFollow the current listening lead (briefing in Bash). Identify the communicating pair from captured traffic. Defend 12 cities and capture all 4 enemy strongholds. Each session commits both bots to randomized orders and a deadline shown above. A false stamped report has the same consequence as an expired timer.\n" +
                "SECURE-TUNNEL EXERCISE: T-02 has maintenance access to both simulated endpoints.\n" +
                "R-01: briefing, then net connect <lead-ip>, sniff. Inspect both IP columns in Packet Capture. Records encrypted metadata only.\n" +
                "T-02: net connect <source-ip> <destination-ip>, tunnel inspect. Authorize each peer with tunnel trust <ip>, then mitm <source-ip> <destination-ip>.\n" +
                "The trusted proxy exposes the inner cipher. It does not decode the order.\n" +
                "Use mitm hold / mitm forward to control delivery; mitm stop to restore the direct tunnel.\n" +
                "Clean up endpoint trust with tunnel revoke <ip> for each observed peer before dispatching.\n" +
                "Both computers share captures/, scripts/ and notes/, with independent shells and connections.\n" +
                "POWER: 10 shared units. Each PC 1; listening 7; Python 5; Bash/Python 5; proxy 1.\n" +
                "Stop R-01 with sniff stop before starting T-02 interception. Stop T-02 recording before running Python.\n" +
                "Use power for a live breakdown. Stopping an action or finishing a job frees its power.\n" +
                "Open Bash from the desktop for commands. Enter your analyzed shift or keyword before testing. Edit scripts in Python Editor; every run takes 30 seconds and uses 5 power.\n" +
                "Open Python Editor from an instrument to export your trial to methods.py. The All methods template supports every cipher. Save your reading to notes/decrypted.txt, or check a paper reading and attach it to the dispatch.\n" +
                "Open the dispatch on the bench, select Date, Action and Destination, then use the rubber stamp.\n");
            Notify("Flip the receiver's metal power switch to begin.");
        }

        private void DisposeSignalsRoom()
        {
            receiverDesk?.Runtime?.Dispose();
            foreach (var texture in new[] { roundPixel, reelLeftArt, reelRightArt, fanArt })
                if (texture != null) Destroy(texture);
        }

        private void UpdateSignalsRoom()
        {
            if (receiverDesk == null) return;
            float dt = Time.unscaledDeltaTime;
            float blend = 1 - Mathf.Exp(-dt * 9);
            Vector2 target = AtComputer ? (ReceiverSeat ? SignalsRoomWorld.ReceiverGlass : SignalsRoomWorld.TransmitterGlass).center : new Vector2(800,450);
            roomCenter = Vector2.Lerp(roomCenter, target, blend);
            roomZoom = Mathf.Lerp(roomZoom, AtComputer ? 3.65f : 1, blend);
            if (!Mission.Paused)
            {
                if (Mission.ReceiverListening || (Mission.RelayEstablished && Mission.Listening)) reelAngle += dt * 100;
                if (fanRunning) fanAngle += dt * 290;
                paperFeed = Mathf.MoveTowards(paperFeed, Mathf.Min(Mission.Captured.Count, 4) * 8, dt * 14);
            }
            foreach (var desk in new[] { receiverDesk, transmitterDesk })
            {
                bool receiver = desk == receiverDesk;
                if (DeskPowered(receiver) && desk.BootUntil == 0 && !Mission.Paused) desk.Desktop.Advance(dt);
                if (DeskPowered(receiver) && !Mission.Paused) desk.ScriptRun?.Advance(dt);
                if (DeskPowered(receiver) && desk.BootUntil > 0 && Time.realtimeSinceStartup >= desk.BootUntil)
                {
                    desk.BootUntil = 0;
                    AddDeskOutput(desk, "CODEBREAKER / " + (receiver ? "RECEIVER 01" : "INTERFERENCE 02") +
                        "\nBash + Python / shared mission workspace\n\n" + Mission.SessionBriefing + "\n\n" +
                        (receiver ? "briefing\nnet connect <lead-ip>\nsniff\n\nPassive capture: encrypted metadata only.\nT-02 writes inner cipher messages to shared captures/." :
                        "EXERCISE / endpoint maintenance access granted\nnet connect <source-ip> <destination-ip>\ntunnel inspect\ntunnel trust <source-ip>\ntunnel trust <destination-ip>\nmitm <source-ip> <destination-ip>\n\nmitm hold / mitm forward / mitm stop") + "\n\nType help for the field manual.\n");
                    desk.FocusInput = true;
                }
            }
            if (Mission.Outcome != MissionOutcome.Active && !outcomePresented)
            { outcomePresented = true; Notify("Command has replied. Read the dispatch on the bench."); }
            ambience.volume = muted?0:Mathf.MoveTowards(ambience.volume,WatchingTraining?.025f:fanRunning?.16f:.025f,Time.unscaledDeltaTime*.12f);
        }

        private void ReceiveDeskPacket(Transmission packet)
        {
            if (receiverDesk == null) return;
            string line = "\n[" + Mission.Clock + "] " + packet.SenderAddress + " > " + packet.RecipientAddress +
                " / " + packet.FileName + "\n" + packet.Ciphertext;
            if (packet.RelayRecorded) AddDeskOutput(transmitterDesk, line);
        }

        private static void AddDeskOutput(DeskSession desk, string value)
        {
            desk.Output += value.TrimEnd() + "\n";
            if (desk.Output.Length > 48000) desk.Output = desk.Output.Substring(desk.Output.Length - 48000);
            desk.Scroll.y = float.MaxValue;
        }

        private void FlipDeskPower(bool receiver)
        {
            var desk = receiver ? receiverDesk : transmitterDesk;
            desk.Generation++;
            desk.Runtime.Dispose(); // Cutting power also terminates this computer's shell process.
            desk.Runtime = new TerminalRuntime(Terminal.Workspace, false);
            if (!receiver) Terminal = desk.Runtime;
            _ = desk.Runtime.ProbeAsync();
            desk.Running = false; desk.ScriptRun = null;
            desk.Desktop.PowerOff(); desk.DesktopMenu=false; desk.DesktopNotice="";
            desk.PacketIndex=desk.CandidateIndex=0; desk.Controls.Clear();
            if (receiver) Mission.ToggleReceiverPower(); else { Mission.TogglePower(); if (!Mission.Powered) Mission.DisconnectCable(); }
            desk.Input = ""; desk.Output = ""; desk.Scroll = Vector2.zero;
            desk.BootUntil = DeskPowered(receiver) ? Time.realtimeSinceStartup + 2.1f : 0;
            if (DeskPowered(receiver)) SetRoomFocus(receiver ? RoomFocus.Receiver : RoomFocus.Transmitter);
            else SetRoomFocus(RoomFocus.Room);
            if(modeledRoom==null)Click();
        }

        private void SetRoomFocus(RoomFocus focus)
        {
            CloseReportDropdown();
            if(roomFocus==RoomFocus.Analysis && focus!=RoomFocus.Analysis){SaveCipherNotebook();NotebookRustle();}
            if(focus==RoomFocus.Analysis && roomFocus!=RoomFocus.Analysis) OpenCipherNotebook();
            if((focus==RoomFocus.Analysis || focus==RoomFocus.Cipher) && selected!=null)awaitingMissionOrder=false;
            roomFocus = focus;
            if (Event.current != null) GUI.FocusControl(null);
            if (AtComputer) CurrentDesk.FocusInput = true;
            if (focus == RoomFocus.Report)
            {
                try { plaintext = Terminal.ReadDecryption() ?? plaintext; }
                catch (IOException ex) { Notify(ex.Message); }
            }
        }

        private async Task RunDeskCommand(DeskSession desk, bool receiver)
        {
            if (desk.Running || desk.Runtime.Busy || desk.BootUntil > 0 || !DeskPowered(receiver) || string.IsNullOrWhiteSpace(desk.Input) ||
                (modeledRoom!=null && desk.Desktop.App!=DesktopApp.Bash && desk.Desktop.App!=DesktopApp.Scripts)) return;
            string input = desk.Input.Trim(); desk.Input = "";
            desk.History.Add(input); desk.HistoryIndex = desk.History.Count;
            AddDeskOutput(desk, "\n" + (receiver ? "rx" : "tx") + "@codebreaker:~$ " + input);
            if (input == "clear") { desk.Output = ""; return; }
            if (input == "exit") { SetRoomFocus(RoomFocus.Room); return; }
            if (input == "new-operation confirm") { StartMission("all"); return; }
            if (input.StartsWith("new-operation confirm ", StringComparison.OrdinalIgnoreCase))
            {
                string choice=input.Substring(22).Trim().ToLowerInvariant();
                if(choice=="all" || CipherCatalogue.TryParse(choice,out _))StartMission(choice);
                else AddDeskOutput(desk,"Choose all or one of: "+string.Join(", ",Array.ConvertAll(CipherCatalogue.All, method=>method.Id))+".");
                return;
            }
            if(input=="new-operation") { AddDeskOutput(desk,"Start a new campaign: new-operation confirm <method or all>. The cipher bench also has a Choose new operation panel.");return; }
            if (DeskCommands.TryExecute(input, Mission, receiver, out var reply)) { AddDeskOutput(desk, reply); return; }
            bool python = System.Text.RegularExpressions.Regex.IsMatch(input, @"\bpython(?:[23](?:\.\d+)?)?\b");
            if (python && !desk.Runtime.Available) { AddDeskOutput(desk, desk.Runtime.Status); return; }
            var power = Mission.Power;
            int computer = receiver ? 0 : 1;
            if (!power.TryStart(computer, PowerActivity.Shell, out var powerReason))
            { desk.DesktopNotice=powerReason; AddDeskOutput(desk, powerReason); return; }
            desk.Running = true;
            desk.Verification = null;
            desk.DesktopNotice = python ? "Running your code. Work on paper while this computer is busy." : "";
            desk.ScriptRun = python ? new ScriptRun() : null;
            int generation = desk.Generation;
            var runtime = desk.Runtime;
            try
            {
                while (desk.ScriptRun != null && !desk.ScriptRun.Complete)
                {
                    await Task.Delay(50);
                    if (this == null || runtime != desk.Runtime || generation != desk.Generation) return;
                }
                if (this == null || runtime != desk.Runtime || generation != desk.Generation) return;
                runtime.PaddingOracle=Mission.OracleRequest;
                var result = await runtime.RunAsync(input);
                Mission.SpendOracleTime();
                if (this != null && runtime == desk.Runtime && generation == desk.Generation)
                {
                    if (result.ExitCode != 0) desk.DesktopNotice = "Python did not finish. Check the error output and your variables.";
                    AddDeskOutput(desk, result.Output.TrimEnd() + "\n[exit " + result.ExitCode + "]");
                    if(input.StartsWith("python3 ",StringComparison.Ordinal) && result.ExitCode==0 && runtime.ReadDecryption()!=null)
                    { desk.Verification=Mission.VerifyCapturedReading(runtime.ReadDecryption()); desk.DesktopNotice=desk.Verification.Message; }
                }
            }
            catch (Exception ex) { if (this != null && runtime == desk.Runtime) AddDeskOutput(desk, ex.Message); }
            finally
            {
                if (runtime == desk.Runtime)
                { desk.Running = false; desk.ScriptRun = null; power.Stop(computer, PowerActivity.Shell); }
            }
        }

        private void HandleRoomKeys()
        {
            var e = Event.current;
            if (HandleReportDropdownKeys(e)) return;
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Escape)
            { SetRoomFocus(RoomFocus.Room); e.Use(); return; }
            if (e.keyCode == KeyCode.F1 && !AtComputer)
            { SetRoomFocus(RoomFocus.Manual); e.Use(); return; }
            if (e.keyCode == KeyCode.F2 && !AtComputer)
            { SetRoomFocus(RoomFocus.Analysis); e.Use(); return; }
            if(roomFocus==RoomFocus.Analysis) { HandleCipherNotebookKeys(e); return; }
            if (roomFocus == RoomFocus.Intercepts && (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow))
            { interceptIndex = Mathf.Clamp(interceptIndex + (e.keyCode == KeyCode.RightArrow ? 1 : -1), 0, Math.Max(0, Mission.Captured.Count-1)); e.Use(); }
            if (!AtComputer || !DeskPowered(ReceiverSeat) || CurrentDesk.BootUntil > 0) return;
            var desk = CurrentDesk;
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
            { _ = RunDeskCommand(desk, ReceiverSeat); e.Use(); }
            else if (e.keyCode == KeyCode.UpArrow && desk.History.Count > 0)
            { desk.HistoryIndex = Math.Max(0, desk.HistoryIndex-1); desk.Input = desk.History[desk.HistoryIndex]; e.Use(); }
            else if (e.keyCode == KeyCode.DownArrow)
            { desk.HistoryIndex = Math.Min(desk.History.Count, desk.HistoryIndex+1); desk.Input = desk.HistoryIndex == desk.History.Count ? "" : desk.History[desk.HistoryIndex]; e.Use(); }
        }

        private void DrawSignalsRoom()
        {
            HandleRoomKeys();
            float pointerScale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            roomPointerInside = new Rect((Screen.width - 1600 * pointerScale) / 2,
                (Screen.height - 900 * pointerScale) / 2, 1600 * pointerScale, 900 * pointerScale).Contains(Input.mousePosition);
            if (roundPixel == null) PrepareRoomAnimationArt();
            hoverObject = null;
            Matrix4x4 canvas = GUI.matrix;
            GUI.matrix = canvas * Matrix4x4.TRS(new Vector3(800-roomCenter.x*roomZoom, 450-roomCenter.y*roomZoom, 0), Quaternion.identity, Vector3.one*roomZoom);
            GUI.DrawTexture(new Rect(0,0,1600,900), signalsRoom.artwork, ScaleMode.StretchToFill);
            bool propsEnabled = roomFocus == RoomFocus.Room || AtComputer;
            DrawRoomAtmosphere(propsEnabled);
            DrawDesk(false, propsEnabled);
            DrawDesk(true, propsEnabled);
            DrawBenchProps(propsEnabled);
            GUI.matrix = canvas;
            if (roomFocus != RoomFocus.Room && !AtComputer)
            {
                FieldUI.Fill(new Rect(0,0,1600,900), new Color(0.07f,0.06f,0.04f,0.6f));
                DrawRoomPaper();
            }
            // A small subtitle is the only non-diegetic HUD; no screen navigation buttons.
            FieldUI.Fill(new Rect(0,854,1600,46), new Color(0.035f,0.04f,0.03f,0.88f));
            string caption = hoverObject ?? (Time.realtimeSinceStartup < toastUntil ? toast :
                (AtComputer ? "ESC  ·  PAUSE / DESK     /     ENTER  ·  EXECUTE     /     ↑ ↓  ·  HISTORY" :
                roomFocus == RoomFocus.Room ? "CODEBREAKER  /  SIGNALS HUT     ·     TOUCH THE EQUIPMENT" : "ESC  ·  PAUSE / DESK"));
            ui.Text(new Rect(28,866,1130,24), caption, 14, FieldUI.Hex("D9C9A1"), ui.Mono);
            string status = Mission.Paused ? "CLOCK PAUSED" : Mission.ReceiverListening ? "● RECEIVER LIVE" : "RECEIVER " + (Mission.ReceiverPowered ? "STANDBY" : "OFF");
            ui.Text(new Rect(1190,866,385,24), status + "  /  " + Mission.Clock, 13, Mission.ReceiverListening ? ReceiverGreen : FieldUI.Amber, ui.Mono, false, TextAnchor.UpperRight);
        }

        private void DrawDesk(bool receiver, bool enabled)
        {
            Rect glass = receiver ? SignalsRoomWorld.ReceiverGlass : SignalsRoomWorld.TransmitterGlass;
            Vector2 toggle = receiver ? SignalsRoomWorld.ReceiverSwitch : SignalsRoomWorld.TransmitterSwitch;
            bool power = DeskPowered(receiver);
            var desk = receiver ? receiverDesk : transmitterDesk;
            Color phosphor = receiver ? ReceiverGreen : TransmitterAmber;
            // Glass stays inside the painted rounded bezel.
            FieldUI.Fill(glass, power ? FieldUI.Hex(receiver ? "102017" : "211D11") : FieldUI.Hex("151A19"));
            if (power)
            {
                if (desk.BootUntil > 0)
                {
                    float progress = 1-Mathf.Clamp01((desk.BootUntil-Time.realtimeSinceStartup)/2.1f);
                    FieldUI.Fill(new Rect(glass.x+4,glass.center.y,(glass.width-8)*progress,.8f),phosphor);
                    ui.Text(new Rect(glass.x+10,glass.y+25,glass.width-20,100),
                        "CODEBREAKER SIGNALS CORPS\n\nVALVES WARMING...\nMEMORY CHECK  OK\nLOADING BASH",6,phosphor,ui.Mono);
                }
                else
                {
                    bool focused = AtComputer && ReceiverSeat == receiver;
                    ui.Text(new Rect(glass.x+8,glass.y+6,glass.width-16,12),receiver ? "R-01  /  PASSIVE RECEIVER" : "T-02  /  INTERFERENCE",6,phosphor,ui.Mono);
                    FieldUI.Wire(new Vector2(glass.x+8,glass.y+19),new Vector2(glass.xMax-8,glass.y+19),new Color(phosphor.r,phosphor.g,phosphor.b,.2f),.4f);
                    DrawDeskScrollback(desk,glass,phosphor,focused);
                    ui.Text(new Rect(glass.x+8,glass.yMax-23,43,13),receiver ? "rx:~$" : "tx:~$",6,phosphor,ui.Mono);
                    if (focused && roomZoom > 3.4f)
                    {
                        var inputStyle = new GUIStyle(ui.InputStyle) { fontSize=6,padding=new RectOffset(),normal={textColor=phosphor},focused={textColor=phosphor} };
                        GUI.SetNextControlName(receiver ? "rx-command" : "tx-command");
                        desk.Input = GUI.TextField(new Rect(glass.x+36,glass.yMax-23,glass.width-46,15),desk.Input,2000,inputStyle);
                        if (desk.FocusInput) { GUI.FocusControl(receiver ? "rx-command" : "tx-command"); desk.FocusInput=false; }
                    }
                    else ui.Text(new Rect(glass.x+36,glass.yMax-23,glass.width-46,15),desk.Input+"_",6,phosphor,ui.Mono);
                    if (desk.Running) ui.Text(new Rect(glass.xMax-55,glass.y+7,45,11),"RUNNING " + "|/-\\"[(int)(Time.realtimeSinceStartup*8)%4],5,phosphor,ui.Mono);
                }
                for(float y=glass.y;y<glass.yMax;y+=3) FieldUI.Fill(new Rect(glass.x,y,glass.width,.5f),new Color(0,0,0,.1f));
                FieldUI.Fill(new Rect(glass.x,glass.y+(Time.realtimeSinceStartup*11)%glass.height,glass.width,2),new Color(phosphor.r,phosphor.g,phosphor.b,.025f));
            }

            if (enabled && !(AtComputer && ReceiverSeat == receiver) && Touch(glass, receiver ? "RECEIVER CRT  ·  " + (power ? "use terminal" : "flip the switch below its right edge") : "INTERFERENCE CRT  ·  " + (power ? "use terminal" : "flip the switch below its right edge")))
            {
                if (power) SetRoomFocus(receiver ? RoomFocus.Receiver : RoomFocus.Transmitter);
                else Notify("The screen is dark. Flip the metal switch on the lower right of the monitor.");
            }
            FieldUI.Fill(new Rect(toggle.x-9,toggle.y-15,18,30),FieldUI.Hex("393B30"));
            Disc(toggle,7,FieldUI.Hex("ACA488"));
            FieldUI.Wire(toggle, toggle+new Vector2(0,power ? -12 : 12),FieldUI.Hex("292D27"),5);
            FieldUI.Wire(toggle, toggle+new Vector2(-1,power ? -12 : 12),FieldUI.Hex("D9D6BE"),3);
            Disc(toggle+new Vector2(-1,power ? -12 : 12),3,FieldUI.Hex("F1E7CC"));
            Disc(toggle+new Vector2(0,-39),4,power ? phosphor : FieldUI.Hex("2B2119"));
            if (power) Disc(toggle+new Vector2(0,-39),7,new Color(phosphor.r,phosphor.g,phosphor.b,0.1f));
            if (enabled && Touch(new Rect(toggle.x-17,toggle.y-22,34,44),(receiver ? "RECEIVER" : "INTERFERENCE")+"  ·  POWER "+(power ? "OFF" : "ON"))) FlipDeskPower(receiver);
            // Engraved identification plates on the keyboard cases.
            var plate = new Rect(receiver ? 369 : 1056,581,205,15);
            FieldUI.Fill(plate,FieldUI.Hex("C3B480"));
            FieldUI.Border(plate,FieldUI.Hex("675C3C"));
            ui.Text(plate,receiver ? "R–01  /  LISTENING POST" : "T–02  /  INTERFERENCE",8,DeskInk,ui.Mono,false,TextAnchor.MiddleCenter);
            if (enabled && Touch(new Rect(receiver ? 333 : 1006,534,300,44),"KEYBOARD  ·  " + (receiver ? "receiver terminal" : "interference terminal")) && power)
                SetRoomFocus(receiver ? RoomFocus.Receiver : RoomFocus.Transmitter);
        }

        private void DrawDeskScrollback(DeskSession desk, Rect glass, Color phosphor, bool focused)
        {
            // Paint only the visible wrapped rows. IMGUI's nested scroll clipping
            // does not reliably follow a zoomed/letterboxed GUI.matrix.
            if (desk.WrappedSource != desk.Output)
            {
                desk.WrappedSource = desk.Output;
                desk.WrappedLines.Clear();
                int columns = Mathf.FloorToInt((glass.width-24)/3.1f);
                foreach (string raw in desk.Output.Replace("\r", "").Split('\n'))
                {
                    string line = raw.Replace("\t", "    ");
                    if (line.Length == 0) desk.WrappedLines.Add("");
                    for (int offset=0;offset<line.Length;offset+=columns)
                        desk.WrappedLines.Add(line.Substring(offset,Math.Min(columns,line.Length-offset)));
                }
            }
            int rows = Mathf.FloorToInt((glass.height-52)/7);
            int last = Math.Max(0,desk.WrappedLines.Count-rows);
            int first = Mathf.FloorToInt(Mathf.Clamp(desk.Scroll.y,0,last));
            if (focused && roomPointerInside && glass.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel)
            {
                first = Mathf.Clamp(first+(Event.current.delta.y>0?3:-3),0,last);
                desk.Scroll.y = first;
                Event.current.Use();
            }
            for (int row=0;row<rows && first+row<desk.WrappedLines.Count;row++)
                ui.Text(new Rect(glass.x+8,glass.y+23+row*7,glass.width-24,7),desk.WrappedLines[first+row],5,phosphor,ui.Mono);
            if (last>0)
            {
                FieldUI.Fill(new Rect(glass.xMax-5,glass.y+24,1,glass.height-55),new Color(phosphor.r,phosphor.g,phosphor.b,.12f));
                FieldUI.Fill(new Rect(glass.xMax-5,glass.y+24+(glass.height-63)*first/last,1,8),new Color(phosphor.r,phosphor.g,phosphor.b,.6f));
            }
        }

        private bool Touch(Rect bounds, string description)
        {
            if (!roomPointerInside || !bounds.Contains(Event.current.mousePosition)) return false;
            hoverObject = description;
            if (Event.current.type != EventType.MouseDown || Event.current.button != 0) return false;
            Event.current.Use(); return true;
        }

        private void PrepareRoomAnimationArt()
        {
            roundPixel = new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++) for(int x=0;x<64;x++)
            { float a = Mathf.Clamp01(32-Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32))); roundPixel.SetPixel(x,y,new Color(1,1,1,a)); }
            roundPixel.Apply();
            if (modeledRoom != null) return;
            reelLeftArt = CutRound(new Rect(716,385,96,96));
            reelRightArt = CutRound(new Rect(833,385,96,96));
            fanArt = CutRound(new Rect(18,216,114,114));
        }
        private Texture2D CutRound(Rect rect)
        {
            Texture2D source = signalsRoom.artwork;
            int w = Mathf.RoundToInt(rect.width*source.width/1600f), h = Mathf.RoundToInt(rect.height*source.height/900f);
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false);
            Color[] pixels = source.GetPixels(Mathf.RoundToInt(rect.x*source.width/1600f),Mathf.RoundToInt((900-rect.yMax)*source.height/900f),w,h);
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            { float d = Vector2.Distance(new Vector2((x+.5f)/w,(y+.5f)/h),Vector2.one*.5f); pixels[y*w+x].a = Mathf.Clamp01((.495f-d)*w); }
            texture.SetPixels(pixels); texture.Apply(); return texture;
        }
        private void Disc(Vector2 center,float radius,Color color)
        {
            Color old=GUI.color; GUI.color=color; GUI.DrawTexture(new Rect(center.x-radius,center.y-radius,radius*2,radius*2),roundPixel); GUI.color=old;
        }
        private static void Spin(Texture2D texture,Rect rect,float angle)
        {
            Matrix4x4 old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(rect.center.x,rect.center.y,0),Quaternion.Euler(0,0,angle),Vector3.one);
            GUI.DrawTexture(new Rect(-rect.width/2,-rect.height/2,rect.width,rect.height),texture);
            GUI.matrix=old;
        }

        private void DrawRoomAtmosphere(bool enabled)
        {
            float t=Time.realtimeSinceStartup;
            // Raindrops stay in the window's panes and avoid its mullions.
            for(int i=0;i<65;i++)
            {
                float x=112+(i*53%410), y=26+Mathf.Repeat(i*41+t*(25+i%7),330);
                if ((x>204&&x<220)||(x>329&&x<344)||(y>156&&y<174)||(y>266&&y<281)||(x>290&&y>284)||(x>350&&y<105)) continue;
                FieldUI.Wire(new Vector2(x,y),new Vector2(x-2,y+7),new Color(.6f,.8f,1,.23f),.7f);
            }
            Spin(fanArt,new Rect(18,216,114,114),fanAngle);
            Spin(reelLeftArt,new Rect(716,385,96,96),reelAngle);
            Spin(reelRightArt,new Rect(833,385,96,96),reelAngle);
            // Moving VU meter and an operational wall clock.
            float signal=Mission.ReceiverListening || Mission.RelayEstablished ? Mathf.Sin(t*8)*11+Mathf.Sin(t*19)*5 : -19;
            FieldUI.Wire(new Vector2(822,540),new Vector2(822+signal,522),DeskInk,1.4f);
            Vector2 clock=new Vector2(790,103);
            Disc(clock,69,FieldUI.Hex("BAA47A"));
            for(int i=0;i<60;i++)
            {
                float a=i*Mathf.PI/30;
                Vector2 v=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
                FieldUI.Wire(clock+v*(i%5==0?58:64),clock+v*67,DeskInk,i%5==0?2:0.7f);
            }
            for(int i=1;i<=12;i++)
            { float a=i*Mathf.PI/6; ui.Text(new Rect(clock.x+Mathf.Sin(a)*49-10,clock.y-Mathf.Cos(a)*49-9,20,19),i.ToString(),12,DeskInk,ui.Serif,false,TextAnchor.MiddleCenter); }
            float seconds=5*3600+52*60+Mission.Elapsed;
            ClockHand(clock,seconds/43200*Mathf.PI*2,32,3,DeskInk);
            ClockHand(clock,seconds/3600*Mathf.PI*2,49,2,DeskInk);
            ClockHand(clock,seconds/60*Mathf.PI*2,57,0.8f,FieldUI.Hex("7C3623"));
            Disc(clock,4,DeskInk);
            // Steam rising off the enamel mug.
            for(int i=0;i<3;i++)
            {
                float y=500-Mathf.Repeat(t*12+i*14,43);
                FieldUI.Wire(new Vector2(271+Mathf.Sin(t+i)*4,y),new Vector2(273+Mathf.Sin(t+i+1)*4,y-9),new Color(.9f,.85f,.7f,.15f),1.5f);
            }
            if (!lampsOn) FieldUI.Fill(new Rect(0,0,1600,900),new Color(.02f,.04f,.08f,.36f));
            if (!enabled) return;
            if(Touch(new Rect(15,205,124,152),"DESK FAN  ·  " + (fanRunning ? "stop" : "start"))) { fanRunning=!fanRunning; Click(); }
            if(Touch(new Rect(721,34,140,140),"WALL CLOCK  ·  " + (Mission.Paused ? "resume operation" : "pause operation"))) { Mission.Paused=!Mission.Paused; Click(); }
            if(Touch(new Rect(373,14,174,97),"WORK LAMP  ·  dim / light")) { lampsOn=!lampsOn; Click(); }
            if(Touch(new Rect(879,148,70,182),"HEADPHONES  ·  " + (muted ? "unmute" : "mute"))) { muted=!muted; Click(); }
            if(Touch(new Rect(714,374,220,182),"TAPE RECORDER  ·  inspect recorded traffic")) SetRoomFocus(RoomFocus.Intercepts);
            if(Touch(new Rect(1000,115,500,173),"WALL MAP  ·  field situation")) SetRoomFocus(RoomFocus.Map);
        }
        private static void ClockHand(Vector2 origin,float angle,float length,float width,Color color) =>
            FieldUI.Wire(origin,origin+new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle))*length,color,width);

        private void DrawBenchProps(bool enabled)
        {
            // A dispatch sheet lying on the counter; its stamp is a physical object.
            Matrix4x4 old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(801,612,0),Quaternion.Euler(0,0,-3),Vector3.one)*Matrix4x4.Translate(new Vector3(-801,-612,0));
            FieldUI.Fill(new Rect(726,580,166,67),new Color(0,0,0,.3f));
            FieldUI.Fill(new Rect(722,576,166,67),DeskPaper);
            ui.Text(new Rect(735,583,140,15),"SIGNALS DISPATCH",10,DeskInk,ui.Mono);
            ui.Text(new Rect(735,602,135,29),Mission.Outcome==MissionOutcome.Active ? "Evidence & assessment\nTo: Westhaven command" : "REPLY FROM COMMAND",8,DeskInk,ui.Mono);
            GUI.matrix=old;
            Disc(new Vector2(915,614),14,FieldUI.Hex("33291B"));
            FieldUI.Fill(new Rect(908,586,14,28),FieldUI.Hex("723F25"));
            Disc(new Vector2(915,585),10,FieldUI.Hex("9C5A35"));
            if (Mission.Captured.Count>0)
            {
                FieldUI.Fill(new Rect(1430,469,121,41+paperFeed),DeskPaper);
                ui.Text(new Rect(1438,478,106,44),"INTERCEPT " + Mission.Captured.Count.ToString("000") + "\n" + Mission.Captured.Last().SenderAddress + " / " + Mission.Captured.Last().RecipientAddress + "\n" + (Mission.Captured.Last().Forwarded ? "DELIVERED" : "HELD AT RELAY"),7,DeskInk,ui.Mono);
                for(int i=0;i<3;i++) FieldUI.Wire(new Vector2(1438,512+i*5),new Vector2(1538,512+i*5),new Color(.3f,.25f,.15f,.3f),.6f);
            }
            if (!enabled) return;
            if(Touch(new Rect(721,573,209,77),"DISPATCH & STAMP  ·  write to command")) SetRoomFocus(RoomFocus.Report);
            if(Touch(new Rect(1370,412,229,181),"TELEPRINTER  ·  read intercepts ("+Mission.Captured.Count+")")) SetRoomFocus(RoomFocus.Intercepts);
            if(Touch(new Rect(7,472,200,83),"CIPHER ANALYSIS KIT  ·  ten instruments and field clues")) SetRoomFocus(RoomFocus.Cipher);
            if(Touch(new Rect(48,559,192,48),"OPERATOR'S HANDBOOK  ·  read the briefing")) SetRoomFocus(RoomFocus.Manual);
            if(Touch(new Rect(211,669,287,92),"DESK DRAWER  ·  open field notes")) SetRoomFocus(RoomFocus.Manual);
        }

        private void PaperBase(string title,string subtitle)
        {
            FieldUI.Fill(new Rect(282,77,1056,729),new Color(0,0,0,.35f));
            FieldUI.Fill(new Rect(270,65,1056,729),DeskPaper);
            FieldUI.Border(new Rect(289,84,1018,691),FieldUI.Hex("B6A174"),1);
            for(int i=0;i<22;i++) FieldUI.Fill(new Rect(293,181+i*25,1010,.6f),new Color(.4f,.35f,.2f,.13f));
            ui.Text(new Rect(314,103,959,48),title,31,DeskInk,ui.Serif);
            ui.Text(new Rect(315,154,959,25),subtitle,13,FieldUI.Hex("756444"),ui.Mono);
        }
        private void DrawRoomPaper()
        {
            if(roomFocus==RoomFocus.Analysis) { DrawCipherNotebook(); return; }
            if(roomFocus==RoomFocus.Manual)
            {
                PaperBase("The night watch","CURRENT LEAD: " + Mission.SessionSender.Label + "    /    Type briefing in Bash");
                if(modeledRoom!=null)
                {
                    ui.Text(new Rect(316,210,455,510),
                        "01  INSTALL THE EQUIPMENT\n\nR-01 starts in bay 1, unplugged.\nT-02 is on the left storage trolley.\n\nLook with A / D or the screen edges.\nClick the top carry handle to lift a PC.\nClick an empty bay to place it.\nRight-click cancels a move.\n\nPick up the loose black power plug.\nClick the outlet beside that same bay.\nPower on, then open Bash on the desktop.\n\n02  INSPECT THE TUNNEL\n\nMap / net scan lists the circuit IPs.\nbriefing gives this session's lead IP.\nR-01: net connect <lead-ip>, then sniff.\nPacket Capture shows both peer IPs.\nT-02 has endpoint maintenance access.\nIts proxy needs trust at both peers.\nUse sniff stop on R-01 before T-02.\nEsc pauses; Return to desk steps back.",16,DeskInk,ui.Mono,true);
                    ui.Text(new Rect(828,210,445,510),
                        "03  TRUST AND INTERCEPT / T-02\n\nnet connect <source-ip> <destination-ip>\ntunnel inspect\ntunnel trust <source-ip>\ntunnel trust <destination-ip>\nmitm <source-ip> <destination-ip>\n\n10 POWER SHARED / type power for load\nPC 1 / listening 7 / proxy 1\nPython or Bash: 5 each\nUse sniff stop before running Python.\n\n04  TIMED CAMPAIGN\n\nF2: a paper desk with pencil, eraser and notes.\nWork out the shift or keyword before spending computer time.\nPython Editor lets you edit scripts.\nRead the session countdown above.\nFalse report or timeout: enemy acts.\nDecode DEFEND: capture an unguarded city.\nProtect 12 cities; capture 4 to win.\nAttach the reading, choose fields, stamp.\nThe wall clock pauses/resumes time.",16,DeskInk,ui.Mono,true);
                    return;
                }
                ui.Text(new Rect(316,210,455,500),
                    "01  LISTEN\n\nFlip the left computer's metal switch.\nIts CRT warms up into a Bash terminal.\n\nnet scan\nbriefing\nnet connect <lead-ip>\nsniff\n\nReturn to desk via Esc. Both directions keep\narriving as metadata, even while you\nuse the other computer.\n\n02  INTERFERE\n\nPower the right computer, then type:\n\nnet connect <source-ip> <destination-ip>\ntunnel inspect\ntunnel trust <source-ip>\ntunnel trust <destination-ip>\nmitm <source-ip> <destination-ip>\nmitm hold\n\nUse mitm forward to release traffic.",17,DeskInk,ui.Mono,true);
                ui.Text(new Rect(828,210,445,500),
                    "03  DECIPHER\n\nRead the teleprinter's paper. Open the\nanalysis kit and choose a tool.\nCopy your trial reading to paper.\n\nOr use real Bash / Python on either CRT:\n\npython3 scripts/crack.py\n\nSave your reading to:\nnotes/decrypted.txt\n\n04  REPORT\n\nOpen the dispatch on the counter. Select\nDate, Action and Destination.\nPress the rubber stamp to send it.\n\nThe wall map shows the field situation.\nThe clock and Esc menu pause time.",16,DeskInk,ui.Mono,true);
                ui.Text(new Rect(316,738,960,25),"The programmable wartime computers are fictional. Each session has fixed orders; the countdown shows when they execute.",12,DeskInk,ui.Mono,true);
            }
            else if(roomFocus==RoomFocus.Report) DrawRoomReport();
            else if(roomFocus==RoomFocus.Intercepts) DrawRoomIntercepts();
            else if(roomFocus==RoomFocus.Cipher) DrawRoomCipher();
            else if(roomFocus==RoomFocus.Map) DrawRoomMap();
        }
        private void DrawRoomIntercepts()
        {
            PaperBase("Intercept register","TELEPRINTER COPY    /    ← → OR MOUSE WHEEL TO TURN THE PAGES");
            if(!Mission.Captured.Any(p=>p.SessionNumber==Mission.SessionNumber))
            { ui.Text(new Rect(317,240,850,260),Mission.SessionBriefing+"\n\nAwaiting an intercepted order. R-01 records metadata; the T-02 proxy supplies cipher text for analysis.",22,DeskInk,ui.Mono,true); return; }
            if(interceptIndex<0 || interceptIndex>=Mission.Captured.Count)interceptIndex=Mission.Captured.FindIndex(p=>p.SessionNumber==Mission.SessionNumber);
            var packet=Mission.Captured[interceptIndex];
            if(Event.current.type==EventType.ScrollWheel)
            { interceptIndex=Mathf.Clamp(interceptIndex+(Event.current.delta.y>0?1:-1),0,Mission.Captured.Count-1); Event.current.Use(); }
            ui.Text(new Rect(317,220,922,86),"MISSION "+packet.SessionNumber+(packet.SessionNumber==Mission.SessionNumber?" / CURRENT":" / ARCHIVED")+"   COPY "+(interceptIndex+1)+" OF "+Mission.Captured.Count+"    /    "+packet.FileName+"\n\n"+NetworkMap.Describe(packet.Sender)+"  →  "+NetworkMap.Describe(packet.Recipient),17,DeskInk,ui.Mono,true);
            ui.Text(new Rect(317,330,925,180),packet.Ciphertext,25,DeskInk,ui.Mono,true);
            ui.Text(new Rect(317,540,925,80),MissionSimulation.ChannelName(packet.Channel)+"\nSource: trusted CODEBREAKER proxy / inner cipher\n"+(packet.Forwarded?"Delivered to recipient":"Held at the relay"),16,DeskInk,ui.Mono,true);
            ui.Text(new Rect(317,665,750,28),"Lift this sheet to take it to the cipher machine.",17,DeskInk,ui.Serif,true);
            ui.Text(new Rect(317,706,700,35),"CASE FILE  /  compare this intercept with the reference pages →",16,FieldUI.Hex("75422D"),ui.Serif,true);
            if(Touch(new Rect(307,700,720,44),"CASE FILE  /  compare cipher methods"))
            { SelectPacket(packet); SetRoomFocus(RoomFocus.Analysis); }
            if(Touch(new Rect(300,307,970,405),"INTERCEPT SHEET  ·  take to the cipher machine"))
            { SelectPacket(packet); SetRoomFocus(RoomFocus.Cipher); }
            ui.Text(new Rect(1190,722,73,40),"›",37,DeskInk,ui.Serif);
            ui.Text(new Rect(1085,722,73,40),"‹",37,DeskInk,ui.Serif);
            if(Touch(new Rect(1180,720,80,43),"PAPER EDGE  ·  next intercept")) interceptIndex=Math.Min(Mission.Captured.Count-1,interceptIndex+1);
            if(Touch(new Rect(1075,720,80,43),"PAPER EDGE  ·  previous intercept")) interceptIndex=Math.Max(0,interceptIndex-1);
        }
        private GUIStyle PaperInput(int size=19) => new GUIStyle(ui.InputStyle)
        { fontSize=size,padding=new RectOffset(0,0,2,2),wordWrap=true,normal={textColor=FieldUI.Hex("334F66")},focused={textColor=FieldUI.Hex("334F66")} };
        private void DrawRoomReport()
        {
            if(missionIntro || reviewingMissionResult)
            {
                PaperBase("Session "+missionResult.Number+" report",missionResult.Status+" / ORDERS EXECUTED AT "+missionResult.ExecutionTime);
                DrawMissionIntroduction();
                return;
            }
            PaperBase(Mission.Outcome==MissionOutcome.Active ? "Intelligence dispatch" : "Reply from Westhaven",Mission.CampaignStatus);
            if(Mission.Outcome!=MissionOutcome.Active)
            {
                ui.Text(new Rect(317,226,927,65),Mission.ResultTitle,40,DeskInk,ui.Serif,true);
                ui.Text(new Rect(317,330,920,237),Mission.CommanderMessage,25,DeskInk,ui.Serif,true);
                ui.Text(new Rect(317,641,920,65),"The operation is complete. Review the wall map or your captured traffic.\nTo begin again, type new-operation confirm at either computer.",17,DeskInk,ui.Mono,true);
                return;
            }
            FieldUI.Fill(new Rect(66,142,1468,646),FieldUI.Hex("F1E8D1"));
            FieldUI.Fill(new Rect(780,170,1,580),FieldUI.Hex("C5B99A"));
            ui.Text(new Rect(106,169,650,35),"ATTACHED ORDER / YOUR TRANSCRIPTION",23,DeskInk,ui.Mono);
            ui.Text(new Rect(106,216,642,65),"Write the complete decoded message here, or attach it from your paper desk or Python Editor. Then fill the three dispatch fields.",18,DeskInk,ui.Serif,true);
            ui.Text(new Rect(844,173,610,65),"Stamping commits this session. A false report has the same consequence as an expired timer.",18,FieldUI.Hex("8D3E30"),ui.Serif,true);
            var writing=new Rect(106,298,641,235);
            for(int line=0;line<8;line++)FieldUI.Fill(new Rect(writing.x,writing.y+28+line*29,writing.width,1),new Color(.30f,.43f,.49f,.18f));
            GUI.SetNextControlName("dispatch-transcription");
            string edited=GUI.TextArea(writing,plaintext,8192,PaperInput(21));
            if(edited!=plaintext)
            {
                plaintext=edited;assessment="";
                try { File.WriteAllText(Path.Combine(Terminal.Workspace,"notes","decrypted.txt"),plaintext); }
                catch(IOException ex){Notify(ex.Message);}
            }
            if(plaintext.Length==0 && GUI.GetNameOfFocusedControl()!="dispatch-transcription")
                ui.Text(new Rect(110,303,630,64),"Click these ruled lines and type the decrypted order…",21,FieldUI.Hex("958970"),ui.Serif,true);
            var readingStatus=Mission.VerifyOrderReading(plaintext);
            ui.Text(new Rect(106,550,642,74),readingStatus.Message,17,VerdictColor(readingStatus),ui.Mono,true);
            var readiness=Mission.AssessReport(WrittenReport());
            ui.Text(new Rect(106,647,642,112),assessment.Length>0?assessment:readiness.Message,19,
                readiness.Accepted?FieldUI.Hex("2E6D4D"):DeskInk,ui.Serif,true);
            HandleReportDropdownPointer();
            DrawReportDropdown(0,new Rect(844,262,610,54),"EXECUTION TIME",roomTime,timeOptions,value=>roomTime=value);
            DrawReportDropdown(1,new Rect(844,394,610,54),"ENEMY ACTION",roomAction,actionOptions,value=>roomAction=value);
            DrawReportDropdown(2,new Rect(844,526,610,54),roomAction=="Defend"?"UNDEFENDED ENEMY CITY TO CAPTURE":"CITY TO REINFORCE",roomTarget,targetOptions,value=>roomTarget=value);
            ui.Text(new Rect(844,612,277,130),roomAction=="Defend"?
                "Choose an enemy stronghold the order leaves unguarded.":
                "Attack describes the enemy order. Our dispatch sends reinforcements to the city you select.",18,DeskInk,ui.Serif,true);
            // Rubber stamp: wooden handle, metal foot, ink pad. Click the object to send.
            float press=Mathf.Max(0,1-(Time.realtimeSinceStartup-stampAt)*3);
            FieldUI.Fill(new Rect(1145,719,126,39),FieldUI.Hex("413F32"));
            FieldUI.Fill(new Rect(1152,724,112,27),FieldUI.Hex("682E27"));
            float sy=press*17;
            FieldUI.Fill(new Rect(1151,696+sy,115,20),FieldUI.Hex("433728"));
            FieldUI.Fill(new Rect(1190,648+sy,38,51),FieldUI.Hex("7D482B"));
            Disc(new Vector2(1209,642+sy),29,FieldUI.Hex("975735"));
            Disc(new Vector2(1202,635+sy),15,new Color(1,.8f,.5f,.16f));
            ui.Text(new Rect(1144,765,130,20),"DISPATCH",12,DeskInk,ui.Mono,false,TextAnchor.MiddleCenter);
            if(Touch(new Rect(1136,606,146,156),"RUBBER STAMP  ·  send the written assessment")) SubmitRoomReport();
            DrawReportDropdownMenu();
            if(missionResult!=null && DeskPaperButton(new Rect(106,810,405,34),"Review session "+missionResult.Number+" report"))
                reviewingMissionResult=true;
        }
        private IntelligenceReport WrittenReport() => new IntelligenceReport
        {
            Plaintext=plaintext,Target=roomTarget,EnemyAction=roomAction,Time=roomTime,
            Recommendation=roomAction=="Defend"?"Capture undefended city":"Reinforce city"
        };
        private void SubmitRoomReport()
        {
            stampAt=Time.realtimeSinceStartup;if(modeledRoom!=null)OfficeSfx(OfficeSound.SetDown,modeledRoom.view.transform.position);else Click();
            CloseReportDropdown();
            int previousResults=Mission.SessionHistory.Count;
            var result=Mission.Submit(WrittenReport());
            assessment=result.Message;
            try { File.WriteAllText(Path.Combine(Terminal.Workspace,"notes","assessment.txt"),(result.Accepted?"ACCEPTED":Mission.SessionHistory.Count>previousResults?"FAILED":"UNAVAILABLE")+"\n"+Mission.Outcome+"\n"+assessment+"\n"); }
            catch(IOException ex) { Notify(ex.Message); }
            if(Mission.SessionHistory.Count>previousResults) ShowMissionResult();
        }

        [Serializable] private sealed class RoomInputState
        {
            public string focus,outcome,receiverOutput,transmitterOutput;
            public bool receiverPower,transmitterPower,receiverConnected,transmitterConnected,listening,relay,forwarding,receiverBusy,transmitterBusy;
            public int captured,receiverCaptured,held,cipherKey;
            public float elapsed;
        }
        private void WriteRoomProbe()
        {
            if(!inputProbe || receiverDesk==null || Time.realtimeSinceStartup<nextProbe) return;
            nextProbe=Time.realtimeSinceStartup+.1f;
            var state=new RoomInputState
            {
                focus=roomFocus.ToString(),outcome=Mission.Outcome.ToString(),receiverPower=Mission.ReceiverPowered,transmitterPower=Mission.Powered,
                receiverConnected=Mission.ReceiverConnected,transmitterConnected=Mission.CableConnected,listening=Mission.ReceiverListening,
                relay=Mission.RelayEstablished,forwarding=Mission.Forwarding,captured=Mission.Captured.Count,held=Mission.PendingPackets,
                receiverCaptured=Mission.TunnelCaptures.Count,cipherKey=cipherKey,elapsed=Mission.Elapsed,
                receiverOutput=receiverDesk.Output,transmitterOutput=transmitterDesk.Output,receiverBusy=receiverDesk.Running,transmitterBusy=transmitterDesk.Running
            };
            File.WriteAllText(Path.Combine(Terminal.Workspace,"input-state.json"),JsonUtility.ToJson(state));
        }
    }
}
