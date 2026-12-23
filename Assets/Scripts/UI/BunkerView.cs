using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        [SerializeField] private BunkerWorld bunker;
        public BunkerWorld Bunker { get => bunker; set => bunker = value; }
        private bool stationOpen, patchOpen, calibrated, dispatchReady, calibrationHeld;
        private StationKind activeStation;
        private int collectedPackets, draggedLead = -1;
        private readonly int[] sockets = { -1, -1, -1 };
        private float frequency = 0.22f, calibrationProgress;
        public bool CanWalkBunker => bunker != null && Mission != null && !stationOpen && !patchOpen && !menuOpen && !briefingOpen && !resetOpen && !Mission.Paused;
        public bool SoundMuted => muted;
        public bool CarryingEvidence => collectedPackets > 0;
        public int UncollectedPackets => Mathf.Max(0, Mission.Captured.Count - collectedPackets);
        private bool LeadsCorrect => sockets[0] == 0 && sockets[1] == 1 && sockets[2] == -1;
        private bool CarrierAligned => frequency >= 0.64f && frequency <= 0.73f;
        private string PatchSender => Mission.TunedChannel == RadioChannel.Command ? "FALCON" : "SUPPLY";

        private void ResetPatch()
        {
            calibrated = false; calibrationProgress = 0;
            for (int i = 0; i < sockets.Length; i++) sockets[i] = -1;
        }

        private void ResetBunker()
        {
            stationOpen = patchOpen = calibrated = dispatchReady = calibrationHeld = false;
            collectedPackets = 0; draggedLead = -1; frequency = 0.22f; calibrationProgress = 0;
            for (int i = 0; i < sockets.Length; i++) sockets[i] = -1;
            if (bunker == null) return;
            bunker.Game = this;
            bunker.player.ResetPosition(bunker.Spawn);
            focusCommand = false;
        }

        private void UpdateBunker()
        {
            if (bunker == null) return;
            if (CanWalkBunker && Input.GetKeyDown(KeyCode.E) && bunker.Nearby != null)
                UseStation(bunker.Nearby);
            if (patchOpen && !menuOpen && !briefingOpen && !resetOpen && !Mission.Paused)
            {
                float direction = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                    (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
                frequency = Mathf.Clamp01(frequency + direction * Time.unscaledDeltaTime * 0.3f);
                bool holding = Input.GetKey(KeyCode.Space) || calibrationHeld;
                calibrationProgress = holding && LeadsCorrect && CarrierAligned ?
                    calibrationProgress + Time.unscaledDeltaTime : Mathf.Max(0, calibrationProgress - Time.unscaledDeltaTime * 2);
                if (calibrationProgress >= 1.2f)
                {
                    calibrated = true; patchOpen = false; calibrationHeld = false; stationOpen = true;
                    Navigate(GamePage.Intercept);
                    AppendOutput("\nPATCH BAY: carrier locked; " + PatchSender + " > CODEBREAKER > WOLF.\nInsert the relay: mitm " + NetworkMap.First(Mission.TunedChannel).Address + " " + NetworkMap.WolfAddress);
                }
            }
        }

        public void UseStation(BunkerStation station)
        {
            if (bunker == null || station == null || !CanWalkBunker ||
                Vector2.Distance(bunker.player.transform.position, station.Approach) > station.reach) return;
            activeStation = station.kind;
            if (station.kind == StationKind.Printer)
            {
                if (UncollectedPackets == 0)
                { Notify(Mission.RelayEstablished ? "The teleprinter is waiting for another transmission." : "No intercepts. Connect the network and insert the relay first."); return; }
                collectedPackets = Mission.Captured.Count;
                if (selected == null) SelectPacket(Mission.Captured[0]);
                Notify("Collected " + collectedPackets + " intercept(s). Carry the dispatch to the cipher bench."); Click(); return;
            }
            if (station.kind == StationKind.Relay && !Mission.CableConnected)
            { Notify("No carrier. Establish the connection at the network desk first."); return; }
            if (station.kind == StationKind.Cipher && collectedPackets == 0)
            { Notify("Collect an intercepted message from the teleprinter first."); return; }
            if (station.kind == StationKind.Command && !dispatchReady && Mission.Outcome == MissionOutcome.Active)
            { Notify("Bring a transcription from the cipher bench before making an assessment."); return; }
            if (station.kind == StationKind.Relay && !calibrated)
            { patchOpen = true; if (Event.current != null) GUI.FocusControl(null); Click(); return; }
            stationOpen = true;
            Navigate(station.kind == StationKind.Network ? GamePage.Network : station.kind == StationKind.Relay ? GamePage.Intercept :
                station.kind == StationKind.Cipher ? GamePage.Workbench : GamePage.Command);
        }

        private void CloseStation()
        {
            stationOpen = patchOpen = calibrationHeld = false; draggedLead = -1;
            scriptOpen = false; if (Event.current != null) GUI.FocusControl(null); focusCommand = false; Click();
        }

        private void DispatchPrepared()
        {
            if (bunker == null) { Navigate(GamePage.Command); return; }
            dispatchReady = true; CloseStation();
            Notify("Transcription packed. Take it to the command table for assessment.");
        }

        private string Objective
        {
            get
            {
                if (Mission.Outcome != MissionOutcome.Active) return Mission.ResultTitle + "  /  Review the reply at the command table.";
                if (!Mission.CableConnected) return "01  CONNECT  /  Find the network desk. Scan and connect to the command circuit.";
                if (!calibrated) return "02  INTERCEPT  /  Patch " + PatchSender + " and WOLF through your relay. Tune the carrier.";
                if (!Mission.RelayEstablished) return "02  INTERCEPT  /  At the relay terminal: mitm " + NetworkMap.First(Mission.TunedChannel).Address + " " + NetworkMap.WolfAddress;
                if (collectedPackets == 0) return Mission.Captured.Count == 0 ? "02  INTERCEPT  /  The relay is live. Listen for the teleprinter." :
                    "02  INTERCEPT  /  A message has arrived. Collect it from the teleprinter.";
                if (!dispatchReady) return "03  DECRYPT  /  Take the intercept to the cipher bench. Recover the enemy order.";
                return "04  EVALUATE  /  Deliver the transcription to the command table. Decide the response.";
            }
        }

        private StationKind ObjectiveStation => !Mission.CableConnected ? StationKind.Network : !Mission.RelayEstablished ? StationKind.Relay :
            collectedPackets == 0 ? StationKind.Printer : !dispatchReady ? StationKind.Cipher : StationKind.Command;

        private void DrawBunker()
        {
            if (stationOpen)
            {
                DrawConsole();
                FieldUI.Fill(new Rect(118, 14, 1364, 43), new Color(0.025f, 0.04f, 0.03f, 0.96f));
                ui.Text(new Rect(137, 23, 970, 25), bunker.Station(activeStation).displayName.ToUpperInvariant() + "  /  EQUIPMENT VIEW", 16, FieldUI.Amber, ui.Mono);
                if (ScreenKey(new Rect(1190, 20, 270, 31), "ESC / RETURN TO BUNKER")) CloseStation();
                return;
            }
            FieldUI.Fill(new Rect(0, 0, 1600, 68), new Color(0.025f, 0.04f, 0.035f, 0.88f));
            ui.Text(new Rect(34, 16, 680, 27), "CODEBREAKER  /  SIGNALS BUNKER", 21, FieldUI.Paper, ui.Mono);
            ui.Text(new Rect(35, 44, 800, 20), "04 NOV 1944    •    OPERATOR ON DUTY", 10, FieldUI.Amber, ui.Mono);
            ui.Text(new Rect(1110, 17, 450, 27), Mission.Paused ? "OPERATION PAUSED" : Mission.Started ? "DAWN IN  " + Mission.Remaining : Mission.CableConnected ? "CIRCUIT CONNECTED" : "CIRCUIT OFFLINE", 21,
                Mission.Started ? FieldUI.Amber : FieldUI.Muted, ui.Mono, false, TextAnchor.MiddleRight);
            ui.Text(new Rect(1130, 45, 430, 20), collectedPackets > 0 ? (dispatchReady ? "SATCHEL / TRANSCRIPTION" : "SATCHEL / ENCRYPTED INTERCEPTS") : "SATCHEL / EMPTY", 10, FieldUI.Muted, ui.Mono, false, TextAnchor.MiddleRight);
            foreach (var station in bunker.stations)
            {
                Vector2 p = bunker.CanvasPoint(station.Approach);
                bool near = bunker.Nearby == station;
                bool goal = station.kind == ObjectiveStation;
                if (!near && !goal && station.kind != StationKind.Printer) continue;
                Color color = near ? FieldUI.Paper : goal ? FieldUI.Amber : FieldUI.Muted;
                float pulse = 0.75f + Mathf.Sin(Time.time * 3) * 0.25f;
                FieldUI.Border(new Rect(p.x - 12, p.y - 5, 24, 10), new Color(color.r, color.g, color.b, pulse), 2);
                string label = near ? "[ E ]  " + station.displayName.ToUpperInvariant() : station.displayName.ToUpperInvariant();
                if (station.kind == StationKind.Printer && UncollectedPackets > 0) label += "  +" + UncollectedPackets;
                var box = new Rect(p.x - 160, p.y + 26, 320, 29);
                FieldUI.Fill(box, new Color(0.025f, 0.04f, 0.03f, near ? 0.95f : 0.78f));
                ui.Text(box, label, near ? 14 : 12, color, ui.Mono, false, TextAnchor.MiddleCenter);
            }
            FieldUI.Fill(new Rect(0, 822, 1600, 78), new Color(0.025f, 0.04f, 0.035f, 0.94f));
            ui.Text(new Rect(34, 835, 1532, 27), Time.realtimeSinceStartup < toastUntil ? toast : Objective, 17,
                Time.realtimeSinceStartup < toastUntil ? FieldUI.Green : FieldUI.Paper, ui.Sans);
            ui.Text(new Rect(34, 871, 1100, 21), "WASD / ARROWS  MOVE     SHIFT  RUN     E  USE / COLLECT     ESC  PAUSE MENU", 12, FieldUI.Muted, ui.Mono);
            ui.Text(new Rect(1160, 870, 406, 21), Mission.RelayEstablished ? "RELAY LIVE  /  " + Mission.Captured.Count.ToString("00") + " MESSAGES" : Mission.CableConnected ? "CARRIER READY / PATCH THE RELAY" : "WAITING FOR CONNECTION", 12,
                Mission.RelayEstablished ? FieldUI.Green : FieldUI.Muted, ui.Mono, false, TextAnchor.MiddleRight);
            if (patchOpen) DrawPatchPanel();
        }

        private void DrawPatchPanel()
        {
            FieldUI.Fill(new Rect(0, 0, 1600, 900), new Color(0, 0, 0, 0.72f));
            FieldUI.Fill(new Rect(350, 155, 900, 590), FieldUI.Hex("293029"));
            FieldUI.Border(new Rect(356, 161, 888, 578), FieldUI.Hex("7C8065"), 3);
            ui.Text(new Rect(390, 187, 820, 34), "RELAY RACK / PATCH THE CONVERSATION", 23, FieldUI.Paper, ui.Mono);
            ui.Text(new Rect(390, 233, 820, 44), "Drag " + PatchSender + " to MONITOR IN and WOLF to MONITOR OUT.\nThen tune the carrier into the green band and hold SPACE to lock.", 15, FieldUI.Amber, ui.Mono, true);
            string[] left = { PatchSender, "WOLF", PatchSender == "FALCON" ? "SUPPLY" : "FALCON" };
            string[] right = { "MONITOR IN", "MONITOR OUT", "GROUND" };
            Color[] colors = { FieldUI.Amber, FieldUI.Green, FieldUI.Red };
            Vector2 Source(int index) => new Vector2(560, 327 + index * 77);
            Vector2 Destination(int index) => new Vector2(1025, 327 + index * 77);
            var e = Event.current;
            for (int i = 0; i < 3; i++)
            {
                Vector2 a = Source(i), b = Destination(i);
                ui.Text(new Rect(390, a.y - 13, 150, 30), left[i], 17, FieldUI.Paper, ui.Mono, false, TextAnchor.MiddleRight);
                ui.Text(new Rect(1060, b.y - 13, 165, 30), right[i], 15, FieldUI.Paper, ui.Mono);
                FieldUI.Fill(new Rect(a.x - 18, a.y - 18, 36, 36), FieldUI.Ink);
                FieldUI.Border(new Rect(a.x - 18, a.y - 18, 36, 36), colors[i], 3);
                FieldUI.Fill(new Rect(b.x - 18, b.y - 18, 36, 36), FieldUI.Ink);
                FieldUI.Border(new Rect(b.x - 18, b.y - 18, 36, 36), FieldUI.Muted, 3);
                if (e.type == EventType.MouseDown && e.button == 0 && new Rect(a.x - 25, a.y - 25, 50, 50).Contains(e.mousePosition))
                { draggedLead = i; sockets[i] = -1; e.Use(); }
                if (sockets[i] >= 0) DrawPatchCord(a, Destination(sockets[i]), colors[i]);
            }
            if (draggedLead >= 0)
            {
                DrawPatchCord(Source(draggedLead), e.mousePosition, colors[draggedLead]);
                if (e.type == EventType.MouseUp)
                {
                    for (int j = 0; j < 3; j++)
                        if (Vector2.Distance(Destination(j), e.mousePosition) < 34)
                        {
                            for (int k = 0; k < 3; k++) if (sockets[k] == j) sockets[k] = -1;
                            sockets[draggedLead] = j; Click();
                        }
                    draggedLead = -1; e.Use();
                }
            }
            ui.Text(new Rect(390, 529, 820, 27), LeadsCorrect ? "CIRCUIT COMPLETE  /  TUNE CARRIER BELOW" : "TWO LEADS REQUIRED  /  LEAVE " + left[2] + " DISCONNECTED", 13,
                LeadsCorrect ? FieldUI.Green : FieldUI.Amber, ui.Mono, false, TextAnchor.MiddleCenter);
            var tune = new Rect(540, 583, 520, 32);
            ui.Text(new Rect(390, 585, 140, 27), "TUNE A / D", 14, FieldUI.Paper, ui.Mono);
            FieldUI.Fill(tune, FieldUI.Ink);
            FieldUI.Fill(new Rect(tune.x + tune.width * 0.64f, tune.y, tune.width * 0.09f, tune.height), new Color(0.2f, 0.5f, 0.3f, 0.7f));
            for (int i = 0; i <= 20; i++) FieldUI.Fill(new Rect(tune.x + i * 26, tune.y + 22, 1, 10), FieldUI.Muted);
            FieldUI.Fill(new Rect(tune.x + frequency * tune.width - 2, tune.y - 4, 4, tune.height + 8), FieldUI.Amber);
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && tune.Contains(e.mousePosition))
            { frequency = Mathf.Clamp01((e.mousePosition.x - tune.x) / tune.width); e.Use(); }
            ui.Text(new Rect(1080, 584, 140, 30), (40 + frequency * 50).ToString("F1") + " kHz", 17, FieldUI.Amber, ui.Mono);
            if (ScreenKey(new Rect(390, 663, 245, 38), "ESC / STEP AWAY")) CloseStation();
            if (ScreenKey(new Rect(650, 663, 180, 38), "UNPATCH"))
            { for (int i = 0; i < 3; i++) sockets[i] = -1; calibrationProgress = 0; }
            var holdRect = new Rect(850, 663, 360, 38);
            FieldUI.Fill(holdRect, FieldUI.Ink);
            FieldUI.Fill(new Rect(holdRect.x, holdRect.y, holdRect.width * Mathf.Clamp01(calibrationProgress / 1.2f), holdRect.height), FieldUI.Hex("446B42"));
            FieldUI.Border(holdRect, LeadsCorrect && CarrierAligned ? FieldUI.Green : FieldUI.Line);
            bool held = GUI.RepeatButton(holdRect, "HOLD SPACE / LOCK CARRIER", ui.Style(14, FieldUI.Paper, ui.Mono, false, TextAnchor.MiddleCenter));
            if (e.type == EventType.Repaint) calibrationHeld = held;
        }

        private static void DrawPatchCord(Vector2 a, Vector2 b, Color color)
        {
            Vector2 prior = a;
            for (int s = 1; s <= 30; s++)
            {
                float t = s / 30f;
                Vector2 point = Vector2.Lerp(a, b, t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 33;
                FieldUI.Wire(prior + Vector2.one * 3, point + Vector2.one * 3, new Color(0, 0, 0, 0.5f), 8);
                FieldUI.Wire(prior, point, color, 5); prior = point;
            }
        }
    }
}
