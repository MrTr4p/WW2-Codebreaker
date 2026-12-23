using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Codebreaker
{
    public enum GamePage { Office, Network, Intercept, Workbench, Command, Map }

    public partial class CodebreakerGame : MonoBehaviour
    {
        public MissionSimulation Mission { get; private set; }
        public TerminalRuntime Terminal { get; private set; }
        public GamePage Page { get; private set; }
        private FieldUI ui;
        private Texture2D consoleArt;
        [SerializeField] private ConsoleScene sceneConsole;
        public ConsoleScene SceneConsole { get => sceneConsole; set => sceneConsole = value; }
        private bool briefingOpen, resetOpen, menuOpen, scriptOpen, codeExpanded;
        private bool outcomePresented, showOutcome;
        private int presentedSessions;
        private bool focusCommand;
        private string toast;
        private float toastUntil, packetFlash, pageChanged;
        private Transmission selected;
        private int cipherKey;
        private string script = TerminalRuntime.StarterScript;
        private string terminalOutput = "";
        private string command = "";
        private Vector2 outputScroll, codeScroll;
        private readonly List<string> commandHistory = new List<string>();
        private int historyIndex;
        private bool commandRunning;
        private string plaintext = "";
        private string assessment = "";
        private string[] timeOptions => Array.ConvertAll(new[] { -900, 0, 900, 1800 }, offset =>
            TimeSpan.FromSeconds(5*3600+52*60+Mission.SessionEndsAt+offset).ToString(@"hhmm"));
        private string[] targetOptions => Mission.Sites.ConvertAll(site => site.Name).ToArray();
        private readonly string[] actionOptions = { "Attack", "Defend" };
        private AudioSource speaker, ambience;
        private AudioClip clickSound, packetSound, humSound;
        private bool muted;
        private readonly Rect glass = new Rect(140, 202, 882, 416);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (SceneManager.GetActiveScene().name != "Main" || FindFirstObjectByType<CodebreakerGame>() != null) return;
            new GameObject("Codebreaker / Game").AddComponent<CodebreakerGame>();
        }

        private void OnEnable()
        {
            // Unity can reload scripts while the scene is playing. Recreate the
            // non-serialized mission/runtime before any Update consumes them.
            if (Mission != null) return;
            Application.targetFrameRate = 60;
            if (modeledRoom == null) modeledRoom = FindFirstObjectByType<ModeledOffice>();
            if (modeledRoom == null) consoleArt = Resources.Load<Texture2D>("Art/SignalsConsole");
            if (sceneConsole == null) sceneConsole = FindFirstObjectByType<ConsoleScene>();
            if (bunker == null) bunker = FindFirstObjectByType<BunkerWorld>();
            if (signalsRoom == null) signalsRoom = FindFirstObjectByType<SignalsRoomWorld>();
            if (Camera.main != null)
            { Camera.main.clearFlags = CameraClearFlags.SolidColor; Camera.main.backgroundColor = FieldUI.Ink; }
            if (speaker == null) speaker = gameObject.AddComponent<AudioSource>();
            if (clickSound == null) clickSound = OfficeFoley.Clip(OfficeSound.Switch);
            if (packetSound == null) packetSound = OfficeFoley.Clip(OfficeSound.Receive);
            if (humSound == null) humSound = OfficeFoley.RoomAir();
            if (ambience == null) ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = humSound; ambience.loop = true; ambience.volume = 0;
            ambience.Play();
            StartMission();
            inputProbe = Array.IndexOf(Environment.GetCommandLineArgs(), "--codebreaker-input-test") >= 0;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--codebreaker-smoke") >= 0)
                StartCoroutine(SmokeSequence());
        }

        private void StartMission(string mode = null)
        {
            DisposeTrainingFilms();
            Terminal?.Dispose();
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Workspace"));
            Terminal = new TerminalRuntime(Path.Combine(root, "shift-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)));
            string[] args = Environment.GetCommandLineArgs();
            bool exercise = Array.IndexOf(args,"--codebreaker-input-test")>=0 || Array.IndexOf(args,"--codebreaker-smoke")>=0;
            if (Array.IndexOf(args,"--codebreaker-random-sessions")>=0) exercise=false;
            int selection=Array.IndexOf(args,"--codebreaker-cipher");
            string chosen=mode ?? (selection>=0 && selection+1<args.Length?args[selection+1]:exercise?"caesar":"aes");
            bool mixed=chosen=="all";
            CipherCatalogue.TryParse(chosen,out var kind);
            nextOperation=mixed?"all":CipherCatalogue.Get(kind).Id;
            benchEvidenceOpen=benchOperationsOpen=false;
            Mission = new MissionSimulation(UnityEngine.Random.Range(3, 24), kind,
                randomSeed: UnityEngine.Random.Range(1, int.MaxValue),
                randomOpening: !exercise, randomSessions: !exercise,
                randomTraffic: !exercise || Array.IndexOf(args,"--codebreaker-live-traffic")>=0,rotateCiphers:mixed);
            File.WriteAllText(Path.Combine(Terminal.Workspace,"field-evidence.txt"),Mission.CipherEvidence);
            File.WriteAllText(Path.Combine(Terminal.Workspace,"listening-lead.txt"),Mission.SessionBriefing);
            Mission.PlaceComputer();
            Mission.SnapshotTaken += snapshot =>
            {
                try { File.WriteAllText(Path.Combine(Terminal.Workspace,"captures",snapshot.FileName),snapshot.Text); }
                catch (IOException ex) { Notify(ex.Message); }
            };
            Mission.TunnelObserved += observation =>
            {
                try
                {
                    Terminal.CaptureTunnel(observation);
                    if (receiverDesk != null) AddDeskOutput(receiverDesk,
                        "\n[ENCRYPTED] " + observation.SenderAddress + " > " + observation.RecipientAddress +
                        "\n" + observation.FileName + " / payload unavailable");
                }
                catch (IOException ex) { Notify(ex.Message); }
            };
            Mission.PacketCaptured += packet =>
            {
                try
                {
                    Terminal.Capture(packet);
                    FollowCurrentMissionPacket(packet);
                    if (selected == null && bunker == null) SelectPacket(packet);
                    if (signalsRoom != null || modeledRoom != null) ReceiveDeskPacket(packet);
                    packetFlash = Time.realtimeSinceStartup + 0.7f;
                    if(modeledRoom!=null)OfficeSfx(OfficeSound.Receive,modeledRoom.computers[0].transform.position);
                    else if(!muted)speaker.PlayOneShot(packetSound,.085f);
                }
                catch (IOException ex) { Notify(ex.Message); }
            };
            selected = null; awaitingMissionOrder = true; cipherKey = 0; scriptOpen = codeExpanded = false;
            outcomePresented = showOutcome = false; presentedSessions = 0; missionIntro = false; missionResult = null; paperVerification = null;
            reviewingMissionResult=false; missionStartNotice="";
            toastUntil = 0;
            script = TerminalRuntime.StarterScript;
            plaintext = assessment = command = "";
            roomTime = roomTarget = roomAction = "";
            CloseReportDropdown();
            commandHistory.Clear(); historyIndex = 0;
            resetOpen = menuOpen = briefingOpen = false;
            commandRunning = false;
            Page = GamePage.Network; focusCommand = true; pageChanged = Time.realtimeSinceStartup;
            outputScroll = codeScroll = Vector2.zero;
            terminalOutput = "CODEBREAKER SIGNALS CORPS / STATION 04\n\n" +
                "Enemy traffic detected. Establish a connection.\n" +
                "  net scan\n  briefing\n\n"+Mission.SessionBriefing+"\nType help for station commands.\n";
            ResetBunker();
            if (modeledRoom != null) ResetModeledOffice();
            else if (signalsRoom != null) ResetSignalsRoom();
            _ = InitializeTerminal(Terminal);
        }

        private async Task InitializeTerminal(TerminalRuntime runtime)
        {
            await runtime.ProbeAsync();
            if (this != null && Terminal == runtime && !runtime.Available) AppendOutput(runtime.Status);
        }

        private void Update()
        {
            if (!Input.GetKey(KeyCode.Escape)) escapeHeld = false;
            if (menuOpen)
            {
                // Gameplay uses unscaled time and raw input, so timeScale alone
                // cannot hold the office, computers or session transitions.
                if (modeledRoom != null) WriteOfficeProbe();
                else if (signalsRoom != null) WriteRoomProbe();
                else WriteInputProbe();
                return;
            }
            UpdateTrainingFilm();
            if(!missionIntro && Mission!=null)Mission.SpendOracleTime();
            if(!missionIntro && Mission!=null) Mission.Advance(Mathf.Min(Time.unscaledDeltaTime,Mission.SessionEndsAt-Mission.Elapsed));
            if(Mission!=null && presentedSessions<Mission.SessionHistory.Count)
            {
                ShowMissionResult();
            }
            UpdateSessionTransition();
            if (modeledRoom != null) { UpdateModeledOffice(); return; }
            if (signalsRoom != null) { UpdateSignalsRoom(); WriteRoomProbe(); return; }
            UpdateBunker();
            WriteInputProbe();
            if (Mission != null && Mission.Outcome != MissionOutcome.Active && !outcomePresented)
            { outcomePresented = true; showOutcome = true; }
        }
        private void OnDestroy()
        {
            if (menuOpen) ResumeGame();
            DisposeTrainingFilms();
            SaveCipherNotebook();
            if(heldNotebook!=null)Destroy(heldNotebook.gameObject);
            Terminal?.Dispose();
            DisposeSignalsRoom();
            foreach (var clip in new[] { clickSound, packetSound, humSound }) if (clip != null) Destroy(clip);
        }

        private void OnGUI()
        {
            if (Mission == null) return;
            bool pauseInput = menuOpen;
            HandlePauseMenuKeys();
            pauseInput |= menuOpen;
            if (ui == null) ui = new FieldUI();
            // Custom paper/CRT hit tests do not all use GUI.enabled. Only render
            // the covered interface; never deliver menu input to those controls.
            bool drawBackground = !pauseInput || Event.current.type == EventType.Repaint || Event.current.type == EventType.Layout;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !menuOpen;
            if (drawBackground) DrawGameInterface();
            if (Mission == null || ui == null) return;
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600 * scale) / 2,
                (Screen.height - 900 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            if (drawBackground)
            {
                if(trainingExpanded && WatchingTraining)DrawExpandedTrainingFilm();else DrawSessionTimer();
            }
            GUI.enabled = enabled;
            if (menuOpen) DrawPauseMenu();
            if (pauseInput && Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout && Event.current.type != EventType.Used)
                Event.current.Use();
            GUI.matrix = Matrix4x4.identity;
        }

        private void DrawGameInterface()
        {
            if (Mission == null) return;
            if (ui == null) ui = new FieldUI();
            GUI.skin.settings.cursorColor = FieldUI.Green;
            GUI.skin.settings.selectionColor = new Color(0.3f, 0.5f, 0.3f, 0.6f);
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600 * scale) / 2,
                (Screen.height - 900 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            if (modeledRoom != null)
            { DrawModeledOffice(); GUI.matrix = Matrix4x4.identity; return; }
            if (signalsRoom != null)
            {
                GUI.BeginGroup(new Rect(0, 0, 1600, 900));
                DrawSignalsRoom();
                GUI.EndGroup();
                GUI.matrix = Matrix4x4.identity;
                // A zoomed illustration can extend beyond IMGUI's transformed
                // group clip. Mask the physical viewport margins explicitly.
                float marginX = (Screen.width - 1600 * scale) / 2;
                float marginY = (Screen.height - 900 * scale) / 2;
                if (marginY > 0)
                {
                    FieldUI.Fill(new Rect(0, 0, Screen.width, marginY), Color.black);
                    FieldUI.Fill(new Rect(0, Screen.height - marginY, Screen.width, marginY), Color.black);
                }
                if (marginX > 0)
                {
                    FieldUI.Fill(new Rect(0, 0, marginX, Screen.height), Color.black);
                    FieldUI.Fill(new Rect(Screen.width - marginX, 0, marginX, Screen.height), Color.black);
                }
                return;
            }
            if (sceneConsole == null && bunker == null) FieldUI.Fill(new Rect(0, 0, 1600, 900), FieldUI.Ink);
            HandleKeys();
            if (showOutcome)
            { showOutcome = false; toastUntil = 0;
                if (bunker == null || (stationOpen && activeStation == StationKind.Command)) Navigate(GamePage.Command);
                else { CloseStation(); Notify(Mission.ResultTitle + " / Reply received at the command table."); }
            }
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !briefingOpen && !resetOpen && !menuOpen;
            if (bunker != null) DrawBunker(); else DrawConsole();
            GUI.enabled = enabled;
            if (briefingOpen) DrawBriefing();
            if (resetOpen) DrawReset();
            GUI.matrix = Matrix4x4.identity;
        }

        private void HandleKeys()
        {
            var e = Event.current;
            if (HandleReportDropdownKeys(e)) return;
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Escape)
            {
                if (briefingOpen) briefingOpen = false;
                else if (resetOpen) resetOpen = false;
                else if (scriptOpen) scriptOpen = false;
                else if (bunker != null && (stationOpen || patchOpen)) CloseStation();
                else PauseGame();
                e.Use(); return;
            }
            if (briefingOpen || resetOpen || menuOpen) return;
            if (bunker != null && !stationOpen) return;
            if (e.keyCode >= KeyCode.F1 && e.keyCode <= KeyCode.F4)
            { SelectStage((int)e.keyCode - (int)KeyCode.F1); e.Use(); return; }
            if (Page == GamePage.Workbench && scriptOpen && e.control && e.keyCode == KeyCode.Return)
            { _ = RunScript(); e.Use(); }
            if (GUI.GetNameOfFocusedControl() == "terminal-command")
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                { _ = RunCommand(); e.Use(); }
                if (e.keyCode == KeyCode.UpArrow && commandHistory.Count > 0)
                { historyIndex = Math.Max(0, historyIndex - 1); command = commandHistory[historyIndex]; e.Use(); }
                if (e.keyCode == KeyCode.DownArrow)
                { historyIndex = Math.Min(commandHistory.Count, historyIndex + 1); command = historyIndex == commandHistory.Count ? "" : commandHistory[historyIndex]; e.Use(); }
            }
            if (Page == GamePage.Workbench && !scriptOpen && (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow))
            { TurnCipher(e.keyCode == KeyCode.RightArrow ? 1 : -1); e.Use(); }
            if (GUI.GetNameOfFocusedControl() == "script-editor" && e.keyCode == KeyCode.Tab)
            {
                var editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
                editor.ReplaceSelection("    "); script = editor.text; e.Use();
            }
        }

        public void Navigate(GamePage page)
        {
            CloseReportDropdown();
            Page = page == GamePage.Office ? GamePage.Network : page;
            if (Event.current != null) GUI.FocusControl(null);
            focusCommand = Page == GamePage.Network || Page == GamePage.Intercept;
            pageChanged = Time.realtimeSinceStartup; Click();
        }
        public bool InstallComputer() => Mission.PlaceComputer();
        private void DrawPart(ConsolePartKind kind, Action draw)
        {
            if (bunker != null) { draw(); return; }
            var part = sceneConsole != null ? sceneConsole.Part(kind) : null;
            if (sceneConsole != null && (part == null || !part.isActiveAndEnabled || !part.GetComponent<SpriteRenderer>().enabled)) return;
            Matrix4x4 old = GUI.matrix;
            if (part != null) GUI.matrix = old * part.DrawingTransform(sceneConsole.DisplayCamera);
            try { draw(); }
            finally { GUI.matrix = old; }
        }
        public void SelectPacket(Transmission packet) { selected = packet; awaitingMissionOrder = false; Terminal.Select(packet); }
        private void Notify(string message) { toast = message; toastUntil = Time.realtimeSinceStartup + 5; }
        private void Click()
        {
            if(modeledRoom!=null)
            {
                if(roomFocus==RoomFocus.Cipher)OfficeSfx(OfficeSound.Switch,modeledRoom.view.transform.position);
                return;
            }
            if(speaker!=null && !muted && !speaker.isPlaying)speaker.PlayOneShot(clickSound,.15f);
        }
        private void AppendOutput(string text)
        {
            terminalOutput += text.TrimEnd() + "\n";
            if (terminalOutput.Length > 60000) terminalOutput = terminalOutput.Substring(terminalOutput.Length - 60000);
            outputScroll.y = float.MaxValue;
        }
        private async Task RunScript()
        {
            if (commandRunning || Terminal.Busy) return;
            try { Terminal.SaveScript(script); }
            catch (IOException ex) { AppendOutput(ex.Message); return; }
            command = "python3 scripts/crack.py"; codeExpanded = false; await RunCommand();
        }
        private async Task RunCommand()
        {
            if (commandRunning || Terminal.Busy || string.IsNullOrWhiteSpace(command)) return;
            string input = command.Trim(); command = "";
            commandHistory.Add(input); historyIndex = commandHistory.Count;
            AppendOutput("\ncodebreaker:~$ " + input);
            if (input == "clear") { terminalOutput = ""; return; }
            if (input == "help")
            {
                AppendOutput(StationCommands.Help + "\n\nBASH: ls captures / cat captures/selected.txt\n" +
                    "PYTHON: python3 scripts/crack.py | grep ATTACK\nSave plaintext to notes/decrypted.txt to import for evaluation."); return;
            }
            string lower = input.ToLowerInvariant();
            if (bunker != null && lower.StartsWith("mitm") && (activeStation != StationKind.Relay || !calibrated))
            { AppendOutput("Use the relay rack: patch both leads and lock the carrier before inserting the relay."); return; }
            if (bunker != null && (lower.StartsWith("net connect ") || lower.StartsWith("net tune ") || lower == "net disconnect") && activeStation != StationKind.Network)
            { AppendOutput("Connection routing is controlled at the network desk."); return; }
            var previousChannel = Mission.TunedChannel;
            if (StationCommands.TryExecute(input, Mission, out var stationOutput))
            {
                AppendOutput(stationOutput);
                if (bunker != null && (!Mission.CableConnected || previousChannel != Mission.TunedChannel)) ResetPatch();
                if (Mission.CableConnected && Page == GamePage.Network)
                {
                    if (bunker == null) Navigate(GamePage.Intercept);
                    else Notify("Link established. Press ESC and go to the relay rack to patch the circuit.");
                }
                return;
            }
            var power = Mission.Power;
            if (!power.TryStart(1, PowerActivity.Shell, out var powerReason))
            { AppendOutput(powerReason); return; }
            commandRunning = true;
            var runtime = Terminal;
            try
            {
                var result = await runtime.RunAsync(input);
                if (this == null || runtime != Terminal) return;
                AppendOutput(result.Output); AppendOutput("[exit " + result.ExitCode + "]");
            }
            catch (Exception ex) { if (this != null) AppendOutput(ex.Message); }
            finally
            {
                power.Stop(1, PowerActivity.Shell);
                if (this != null && runtime == Terminal) commandRunning = false;
            }
        }
    }
}
