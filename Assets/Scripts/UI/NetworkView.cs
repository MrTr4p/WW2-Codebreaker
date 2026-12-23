using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private void DrawComputerWorkspace()
        {
            ScreenHeading(Page == GamePage.Network ? "01 / ESTABLISH CONNECTION" : "02 / INTERCEPT THE CONVERSATION",
                Mission.RelayEstablished ? "RELAY INSERTED" : Mission.CableConnected ? "LINK UP" : "LINK DOWN");
            // Input gets a stable control ID before any expanding output.
            DrawShell(new Rect(151, 374, 855, 233));
            DrawNetwork();
        }

        private void ScreenHeading(string title, string state)
        {
            ui.Text(new Rect(152, 207, 590, 28), title, 16, Phosphor, ui.Mono);
            ui.Text(new Rect(737, 210, 266, 25), state, 12, DimPhosphor, ui.Mono, false, TextAnchor.UpperRight);
            FieldUI.Fill(new Rect(152, 245, 850, 1), DimPhosphor);
        }

        private void DrawNetwork()
        {
            string sender = NetworkMap.First(Mission.TunedChannel).Callsign;
            bool relay = Mission.RelayEstablished;
            Color c = relay ? Phosphor : DimPhosphor;
            float mid = 574;
            ui.Text(new Rect(158, 263, 190, 23), sender, 19, Phosphor, ui.Mono);
            ui.Text(new Rect(158, 294, 195, 21), NetworkMap.First(Mission.TunedChannel).Address, 11, DimPhosphor, ui.Mono);
            ui.Text(new Rect(820, 263, 181, 23), NetworkMap.Second(Mission.TunedChannel).Callsign, 19, Phosphor, ui.Mono, false, TextAnchor.UpperRight);
            ui.Text(new Rect(820, 294, 181, 21), NetworkMap.Second(Mission.TunedChannel).Address, 11, DimPhosphor, ui.Mono, false, TextAnchor.UpperRight);
            FieldUI.Wire(new Vector2(320, 279), new Vector2(494, 279), c);
            FieldUI.Wire(new Vector2(659, 279), new Vector2(853, 279), c);
            ui.Text(new Rect(mid - 79, 262, 158, 26), relay ? "CODEBREAKER" : "- BYPASS -", 17,
                relay ? FieldUI.Amber : DimPhosphor, ui.Mono, false, TextAnchor.MiddleCenter);
            ui.Text(new Rect(mid - 125, 296, 250, 21), relay ? "YOU ARE IN THE MIDDLE" : "RELAY NOT INSERTED", 10,
                relay ? Phosphor : DimPhosphor, ui.Mono, false, TextAnchor.MiddleCenter);
            if (relay && !Mission.Paused && Mission.Outcome == MissionOutcome.Active)
            {
                for (int i = 0; i < 2; i++)
                {
                    float progress = Mathf.Repeat(Time.realtimeSinceStartup * 0.24f + i * 0.5f, 1);
                    float x = Mathf.Lerp(328, 846, progress);
                    if (x < 494 || x > 659) FieldUI.Fill(new Rect(x, 275, 8, 8), FieldUI.Amber);
                    x = Mathf.Lerp(846, 328, progress);
                    if (x < 494 || x > 659) FieldUI.Fill(new Rect(x, 285, 5, 3), Phosphor);
                }
            }
            string hint = !Mission.CableConnected ? "NEXT > net scan" : !relay ? (bunker != null && activeStation == StationKind.Network ? "ESC > VISIT THE RELAY RACK TO PATCH THE CIRCUIT" : "NEXT > tunnel inspect / mitm " + NetworkMap.First(Mission.TunedChannel).Address + " " + NetworkMap.Second(Mission.TunedChannel).Address) :
                Mission.Captured.Count == 0 ? "Listening for the next transmission..." :
                Mission.Captured.Count.ToString("00") + " CAPTURED   /   " + Mission.PendingPackets.ToString("00") + (bunker != null ? " HELD   /   COLLECT THE TELEPRINTER DISPATCH" : " HELD   /   PRESS 03 DECRYPT");
            ui.Text(new Rect(152, 333, 850, 24), hint, 13, relay ? Phosphor : FieldUI.Amber, ui.Mono);
            FieldUI.Fill(new Rect(152, 365, 850, 1), new Color(0.35f, 0.55f, 0.42f, 0.3f));
        }

        private bool ScreenKey(Rect rect, string text, bool enabled = true)
        {
            bool old = GUI.enabled; GUI.enabled = old && enabled;
            bool hover = rect.Contains(Event.current.mousePosition) && GUI.enabled;
            FieldUI.Fill(rect, hover ? new Color(0.35f, 0.6f, 0.4f, 0.22f) : new Color(0.06f, 0.15f, 0.1f, 0.45f));
            FieldUI.Border(rect, enabled ? DimPhosphor : FieldUI.Line);
            bool clicked = GUI.Button(rect, text, ui.Style(13, enabled ? Phosphor : FieldUI.Line, ui.Mono, false, TextAnchor.MiddleCenter));
            GUI.enabled = old;
            if (clicked) Click();
            return clicked;
        }

        private void DrawShell(Rect area)
        {
            float inputY = area.yMax - 34;
            ui.Text(new Rect(area.x, inputY + 5, 25, 27), ">", 19, Phosphor, ui.Mono);
            GUI.SetNextControlName("terminal-command");
            command = GUI.TextField(new Rect(area.x + 26, inputY, area.width - 122, 34), command, 4000, ui.InputStyle);
            if (focusCommand && Event.current.type == EventType.Repaint)
            { GUI.FocusControl("terminal-command"); focusCommand = false; }
            if (ScreenKey(new Rect(area.xMax - 86, inputY, 86, 33), commandRunning ? "..." : "ENTER", !commandRunning && !Terminal.Busy)) _ = RunCommand();
            FieldUI.Fill(new Rect(area.x, inputY - 5, area.width, 1), DimPhosphor);
            float contentWidth = area.width - 24;
            float height = Mathf.Max(area.height - 49, ui.OutputStyle.CalcHeight(new GUIContent(terminalOutput), contentWidth) + 10);
            outputScroll = GUI.BeginScrollView(new Rect(area.x, area.y, area.width, area.height - 48), outputScroll,
                new Rect(0, 0, contentWidth, height));
            GUI.TextArea(new Rect(0, 0, contentWidth, height), terminalOutput, ui.OutputStyle);
            GUI.EndScrollView();
        }
    }
}
