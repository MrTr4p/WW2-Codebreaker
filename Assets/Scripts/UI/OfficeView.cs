using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private static readonly Color Phosphor = FieldUI.Hex("A2D6A7");
        private static readonly Color DimPhosphor = FieldUI.Hex("608C72");
        private static readonly Color TapeInk = FieldUI.Hex("443B2A");
        private int Stage => Page == GamePage.Network ? 0 : Page == GamePage.Intercept ? 1 : Page == GamePage.Workbench ? 2 : 3;

        private void DrawConsole()
        {
            if ((sceneConsole == null || bunker != null) && consoleArt != null) GUI.DrawTexture(new Rect(0, 0, 1600, 900), consoleArt, ScaleMode.StretchToFill);
            // All interaction is registered before the variable-length screen content,
            // keeping keyboard control IDs stable while packets and output arrive.
            DrawHardwareKeys();
            DrawTransport();
            DrawPart(ConsolePartKind.MainDisplay, DrawMainDisplay);
            DrawPart(ConsolePartKind.Scope, DrawScope);
            DrawPart(ConsolePartKind.Paper, DrawTeleprinter);
            ui.Text(new Rect(135, 868, 1360, 24),
                bunker != null ? "ESC  PAUSE / DESK     |     SCROLL / ARROWS  CIPHER DIAL     |     VISIT THE EQUIPMENT TO CHANGE STATIONS" : "F1-F4  STATION KEYS     |     SCROLL / ARROWS  CIPHER DIAL     |     ESC  PAUSE MENU",
                12, FieldUI.Hex("C6B18B"), ui.Mono, false, TextAnchor.MiddleCenter);
            if (Time.realtimeSinceStartup < toastUntil)
            {
                FieldUI.Fill(new Rect(144, 643, 868, 30), new Color(0.025f, 0.04f, 0.03f, 0.96f));
                ui.Text(new Rect(153, 648, 850, 23), toast, 12, FieldUI.Amber, ui.Mono, false, TextAnchor.MiddleCenter);
            }
        }

        private void DrawMainDisplay()
        {
            switch (Page)
            {
                case GamePage.Network:
                case GamePage.Intercept: DrawComputerWorkspace(); break;
                case GamePage.Workbench: DrawWorkbench(); break;
                case GamePage.Map:
                case GamePage.Command: DrawCommand(); break;
            }
            for (float y = 189; y < 634; y += 4)
                FieldUI.Fill(new Rect(126, y, 910, 1), new Color(0, 0, 0, 0.12f));
            float fade = Mathf.Clamp01(1 - (Time.realtimeSinceStartup - pageChanged) * 6);
            if (fade > 0) FieldUI.Fill(glass, new Color(0, 0.025f, 0.02f, fade * 0.7f));
        }

        private void DrawHardwareKeys()
        {
            for (int i = 0; i < 4; i++)
            {
                int stage = i;
                DrawPart((ConsolePartKind)((int)ConsolePartKind.ConnectKey + i), () => DrawHardwareKey(stage));
            }
        }

        private void DrawHardwareKey(int i)
        {
            string[] labels = { "CONNECT", "INTERCEPT", "DECRYPT", "EVALUATE" };
            float[] xs = { 153, 357, 563, 774 };
            Rect key = new Rect(xs[i], 744, 146, 68);
            bool active = Stage == i;
            bool available = i == 0 || (i == 1 ? Mission.CableConnected : Mission.Captured.Count > 0);
            bool hover = key.Contains(Event.current.mousePosition);
            if (active) FieldUI.Fill(new Rect(key.x - 2, key.y - 2, key.width + 4, key.height + 4), new Color(0.7f, 0.85f, 0.5f, 0.17f));
            if (hover && GUI.enabled) FieldUI.Border(key, FieldUI.Amber, 2);
            FieldUI.Fill(new Rect(key.center.x - 17, 732, 34, 4), active ? Phosphor : FieldUI.Hex("302E22"));
            ui.Text(new Rect(key.x, 751, key.width, 21), "0" + (i + 1), 12, TapeInk, ui.Mono, false, TextAnchor.MiddleCenter);
            ui.Text(new Rect(key.x, 773, key.width, 28), labels[i], 16,
                available ? FieldUI.Hex("241F16") : FieldUI.Hex("716048"), ui.Mono, false, TextAnchor.MiddleCenter);
            if (GUI.Button(key, GUIContent.none, GUIStyle.none)) SelectStage(i);
        }

        private void SelectStage(int stage)
        {
            if (bunker != null)
            { Notify("Visit the " + (stage == 0 ? "network desk" : stage == 1 ? "relay rack" : stage == 2 ? "cipher bench" : "command table") + " in the bunker. ESC to step away."); return; }
            if (stage == 1 && !Mission.CableConnected) { Notify("Read briefing, then connect to the observed pair with net connect <ip> <peer-ip>"); return; }
            if (stage >= 2 && Mission.Captured.Count == 0) { Notify("Insert your relay and capture a transmission first."); return; }
            Navigate(stage == 0 ? GamePage.Network : stage == 1 ? GamePage.Intercept : stage == 2 ? GamePage.Workbench : GamePage.Command);
        }

        private void DrawTransport()
        {
            DrawPart(ConsolePartKind.PauseKnob, () =>
            {
                if (GUI.Button(new Rect(1515, 233, 53, 57), GUIContent.none, GUIStyle.none) && Mission.Outcome == MissionOutcome.Active)
                { Mission.Paused = !Mission.Paused; Click(); }
                ui.Text(new Rect(1505, 290, 72, 20), Mission.Paused ? "RESUME" : "PAUSE", 10, FieldUI.Amber, ui.Mono, false, TextAnchor.MiddleCenter);
            });
            DrawPart(ConsolePartKind.AudioKnob, () =>
            {
                if (GUI.Button(new Rect(1515, 180, 54, 55), GUIContent.none, GUIStyle.none)) { muted = !muted; ambience.mute = muted; Click(); }
                ui.Text(new Rect(1504, 217, 74, 18), muted ? "MUTED" : "AUDIO", 10, FieldUI.Amber, ui.Mono, false, TextAnchor.MiddleCenter);
            });
            DrawPart(ConsolePartKind.ManualKnob, () =>
            {
                if (GUI.Button(new Rect(1515, 306, 54, 55), GUIContent.none, GUIStyle.none)) { briefingOpen = true; Click(); }
                ui.Text(new Rect(1505, 363, 72, 18), "MANUAL", 10, FieldUI.Amber, ui.Mono, false, TextAnchor.MiddleCenter);
            });
            ui.Text(new Rect(1305, 76, 100, 41), "04 NOV\n1944", 13, TapeInk, ui.Mono, false, TextAnchor.MiddleCenter);
            // The large physical dial also controls decryption, with a visible needle.
            if (Page == GamePage.Workbench && !scriptOpen && selected != null)
            {
                DrawPart(ConsolePartKind.CipherDial, () =>
                {
                Vector2 center = new Vector2(1208, 801);
                float a = (cipherKey * 360f / 26f - 90) * Mathf.Deg2Rad;
                FieldUI.Wire(center, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 53, FieldUI.Amber, 3);
                Rect dial = new Rect(1124, 708, 171, 154);
                if (dial.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel && GUI.enabled)
                { TurnCipher(Event.current.delta.y > 0 ? 1 : -1); Event.current.Use(); }
                if (GUI.Button(dial, GUIContent.none, GUIStyle.none)) TurnCipher(Event.current.mousePosition.x < center.x ? -1 : 1);
                });
                ui.Text(new Rect(1318, 722, 180, 53), "CIPHER SHIFT\n<  " + cipherKey.ToString("00") + "  >", 16, FieldUI.Amber, ui.Mono, false, TextAnchor.MiddleCenter);
            }
            else ui.Text(new Rect(1320, 723, 178, 50), "SIGNALS CORPS\nSTATION 04", 13, FieldUI.Amber, ui.Mono, false, TextAnchor.MiddleCenter);
        }

        private void DrawScope()
        {
            bool live = Mission.RelayEstablished && Mission.Listening && Mission.Outcome == MissionOutcome.Active;
            string status = Mission.Outcome != MissionOutcome.Active ? "OPERATION CLOSED" : Mission.Paused ? "CLOCK PAUSED" :
                live ? (Mission.Forwarding ? "RELAY / FORWARD" : "RELAY / HOLD") : Mission.CableConnected ? "LINK / STANDBY" : "NO CARRIER";
            ui.Text(new Rect(1161, 203, 289, 23), status, 12, Phosphor, ui.Mono);
            FieldUI.Grid(new Rect(1161, 237, 287, 66), 18);
            float t = Mission.Paused || !live ? 0 : Time.realtimeSinceStartup;
            for (int i = 0; i < 142; i++)
            {
                float x = 1162 + i * 2;
                float y = 269 + (live ? Mathf.Sin(i * 0.23f + t * 7) * Mathf.Sin(i * 0.053f - t) * 22 : Mathf.Sin(i * 0.13f) * 1.5f);
                FieldUI.Fill(new Rect(x, y, 2, 2), live ? Phosphor : DimPhosphor);
            }
            ui.Text(new Rect(1161, 313, 286, 26), Mission.Started ? "T - " + Mission.Remaining + "    " + Mission.Captured.Count.ToString("00") + " RX" : "05:52:00     READY", 17, Phosphor, ui.Mono);
            if (Time.realtimeSinceStartup < packetFlash) FieldUI.Fill(new Rect(1436, 207, 8, 8), FieldUI.Amber);
        }

        private void DrawTeleprinter()
        {
            var ink = TapeInk;
            ui.Text(new Rect(1166, 429, 320, 24), "OPERATION / CODEBREAKER", 14, ink, ui.Mono);
            FieldUI.Fill(new Rect(1166, 461, 319, 1), new Color(0.3f, 0.25f, 0.15f, 0.35f));
            string heading, body;
            if (Mission.Outcome != MissionOutcome.Active)
            { heading = Mission.Outcome == MissionOutcome.Success ? "DISPATCH ACCEPTED" : "OBJECTIVE LOST"; body = Mission.ResultTitle + "\n\n" + Mission.Sites[1].Activity + "\n\nFull reply on the tactical CRT."; }
            else if (!string.IsNullOrWhiteSpace(plaintext) && Page == GamePage.Command)
            { heading = "TRANSCRIPTION / EVIDENCE"; body = plaintext; }
            else if (selected != null)
            { heading = "RX " + selected.Id.ToString("000") + " / " + selected.Sender.Split('/')[0].Trim(); body = selected.Ciphertext; }
            else
            { heading = "YOUR ORDERS"; body = "Read briefing for your listening lead. Identify its peer from captured traffic.\n\nRecover their next order. Identify the objective, action and hour.\n\nOur reserve awaits your word."; }
            ui.Text(new Rect(1166, 477, 318, 24), heading, 12, ink, ui.Mono);
            // Bounded paper area prevents long generated messages from spilling onto hardware.
            GUI.BeginGroup(new Rect(1166, 510, 318, 126));
            ui.Text(new Rect(0, 0, 318, 200), body, 14, ink, ui.Mono, true);
            GUI.EndGroup();
            if (selected != null && Mission.Outcome == MissionOutcome.Active)
            {
                if (PaperKey(new Rect(1166, 642, 44, 24), "<")) CyclePacket(-1);
                if (PaperKey(new Rect(1436, 642, 44, 24), ">")) CyclePacket(1);
                ui.Text(new Rect(1214, 642, 218, 24), (Mission.Captured.IndexOf(selected) + 1) + " / " + Mission.Captured.Count + "  INTERCEPTS", 11, ink, ui.Mono, false, TextAnchor.MiddleCenter);
            }
            else ui.Text(new Rect(1166, 644, 318, 23), "WAR OFFICE  /  SECRET", 11, ink, ui.Mono);
        }

        private bool PaperKey(Rect rect, string label)
        {
            FieldUI.Border(rect, TapeInk);
            return GUI.Button(rect, label, ui.Style(13, TapeInk, ui.Mono, false, TextAnchor.MiddleCenter));
        }
        private void CyclePacket(int direction)
        {
            int count = bunker != null ? collectedPackets : Mission.Captured.Count;
            if (count == 0) return;
            int index = selected == null ? 0 : Mission.Captured.IndexOf(selected);
            SelectPacket(Mission.Captured[(index + direction + count) % count]); Click();
        }

        private void DrawModal(string title, string subtitle)
        {
            FieldUI.Fill(new Rect(0, 0, 1600, 900), new Color(0, 0, 0, 0.75f));
            FieldUI.Fill(new Rect(462, 194, 676, 451), FieldUI.Ink);
            FieldUI.Border(new Rect(468, 200, 664, 439), DimPhosphor, 2);
            ui.Text(new Rect(500, 231, 600, 37), title, 24, Phosphor, ui.Mono);
            ui.Text(new Rect(500, 281, 600, 44), subtitle, 14, FieldUI.Muted, ui.Mono, true);
        }
        private void DrawBriefing()
        {
            DrawModal("FIELD MANUAL / 04", "Intercept, decipher, dispatch. The session countdown starts when recording begins.");
            ui.Text(new Rect(500, 339, 600, 180),
                "01 CONNECT   briefing, net scan; monitor the lead IP on R-01\n\n" +
                "02 INTERCEPT Patch and tune the relay rack.\n" +
                "             mitm <source-ip> <destination-ip>; collect the printout.\n\n" +
                "03 DECRYPT   Turn the dial until the words make sense.\n" +
                "             Pack the reading; carry it to command.\n\n" +
                "04 EVALUATE  Identify target, action, time and response.", 14, Phosphor, ui.Mono);
            if (ui.Button(new Rect(500, 558, 600, 40), "RETURN TO STATION", true)) briefingOpen = false;
        }
        private void DrawReset()
        {
            DrawModal("BEGIN A NEW OPERATION?", "A fresh cipher and a new clock. Previous workspace files are preserved.");
            if (ui.Button(new Rect(500, 418, 600, 42), "BEGIN NEW OPERATION", true)) StartMission();
            if (ui.Button(new Rect(500, 486, 600, 42), "KEEP CURRENT OPERATION")) resetOpen = false;
        }
    }
}
