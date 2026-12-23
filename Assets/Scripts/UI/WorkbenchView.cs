using System.IO;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private string Candidate => selected == null ? "" : CaesarCipher.Transform(selected.Ciphertext, -cipherKey);
        private void TurnCipher(int delta) { cipherKey = (cipherKey + delta + 26) % 26; Click(); }

        private void DrawWorkbench()
        {
            ScreenHeading("03 / CRYPTANALYSIS", scriptOpen ? "PYTHON / BASH" : "ALPHABET SHIFT");
            if (ScreenKey(new Rect(842, 257, 160, 29), scriptOpen ? "< CIPHER DIAL" : "PYTHON / BASH"))
            { scriptOpen = !scriptOpen; GUI.FocusControl(null); }
            if (scriptOpen) { DrawScriptPane(); return; }
            if (selected == null)
            { ui.Text(new Rect(152, 302, 850, 60), "No message selected. Establish an intercept first.", 17, Phosphor, ui.Mono); return; }
            ui.Text(new Rect(152, 261, 670, 26), "INTERCEPT " + selected.Id.ToString("000") + "  /  " +
                selected.SenderAddress + " > " + selected.RecipientAddress, 13, DimPhosphor, ui.Mono);
            ui.Text(new Rect(152, 302, 848, 55), selected.Ciphertext, 17, Phosphor, ui.Mono, true);
            FieldUI.Fill(new Rect(152, 373, 850, 1), DimPhosphor);
            ui.Text(new Rect(152, 388, 162, 46), "CIPHER\nPLAIN", 12, DimPhosphor, ui.Mono);
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            for (int i = 0; i < 26; i++)
            {
                float x = 238 + i * 22.5f;
                ui.Text(new Rect(x, 384, 22, 27), alphabet[i].ToString(), 16, DimPhosphor, ui.Mono);
                ui.Text(new Rect(x, 409, 22, 27), alphabet[(i - cipherKey + 26) % 26].ToString(), 16, Phosphor, ui.Mono);
            }
            if (ScreenKey(new Rect(840, 384, 42, 49), "<")) TurnCipher(-1);
            ui.Text(new Rect(885, 393, 68, 36), cipherKey.ToString("00"), 24, FieldUI.Amber, ui.Mono, false, TextAnchor.MiddleCenter);
            if (ScreenKey(new Rect(960, 384, 42, 49), ">")) TurnCipher(1);
            ui.Text(new Rect(152, 451, 850, 21), "YOUR READING / TURN THE DIAL UNTIL THE ORDER MAKES SENSE", 11, DimPhosphor, ui.Mono);
            ui.Text(new Rect(152, 481, 850, 64), Candidate, 18, FieldUI.Amber, ui.Mono, true);
            if (ScreenKey(new Rect(152, 569, 218, 34), "< PREVIOUS MESSAGE")) CyclePacket(-1);
            if (ScreenKey(new Rect(383, 569, 199, 34), "NEXT MESSAGE >")) CyclePacket(1);
            if (ScreenKey(new Rect(627, 569, 375, 34), bunker != null ? "PACK TRANSCRIPTION / TAKE TO COMMAND" : "ATTACH READING & EVALUATE >"))
            {
                try
                {
                    plaintext = Candidate;
                    File.WriteAllText(Path.Combine(Terminal.Workspace, "notes", "decrypted.txt"), plaintext + "\n");
                    DispatchPrepared();
                }
                catch (IOException ex) { Notify(ex.Message); }
            }
        }

        private void DrawScriptPane()
        {
            // Shell before editor so changing line count cannot steal shell focus.
            if (!codeExpanded) DrawShell(new Rect(152, 462, 850, 144));
            if (ScreenKey(new Rect(640, 257, 190, 29), codeExpanded ? "SPLIT VIEW" : "EXPAND EDITOR"))
            { codeExpanded = !codeExpanded; GUI.FocusControl(null); }
            ui.Text(new Rect(152, 261, 430, 24), "scripts/crack.py  /  CTRL+ENTER runs", 12, DimPhosphor, ui.Mono);
            string[] lines = script.Split('\n');
            int longest = 0;
            foreach (string line in lines) longest = Mathf.Max(longest, line.Length);
            float width = Mathf.Max(825, longest * 8.5f + 20);
            float editorHeight = codeExpanded ? 249 : 119;
            float controlsY = codeExpanded ? 569 : 427;
            float height = Mathf.Max(editorHeight - 2, lines.Length * 20 + 10);
            codeScroll = GUI.BeginScrollView(new Rect(152, 299, 850, editorHeight), codeScroll, new Rect(0, 0, width, height));
            GUI.SetNextControlName("script-editor");
            script = GUI.TextArea(new Rect(0, 0, width, height), script, 24000, ui.CodeStyle);
            GUI.EndScrollView();
            if (ScreenKey(new Rect(152, controlsY, 146, 27), "SAVE"))
            { try { Terminal.SaveScript(script); Notify("Saved scripts/crack.py"); } catch (IOException ex) { Notify(ex.Message); } }
            if (ScreenKey(new Rect(310, controlsY, 146, 27), "STARTER")) script = TerminalRuntime.StarterScript;
            if (ScreenKey(new Rect(468, controlsY, 146, 27), "FREQUENCY")) script = TerminalRuntime.FrequencyScript;
            if (bunker != null && ScreenKey(new Rect(625, controlsY, 100, 27), "PACK NOTES"))
            {
                try
                {
                    var notes = Terminal.ReadDecryption();
                    if (string.IsNullOrWhiteSpace(notes)) Notify("Save your plaintext to notes/decrypted.txt first.");
                    else { plaintext = notes; DispatchPrepared(); }
                }
                catch (IOException ex) { Notify(ex.Message); }
            }
            if (ScreenKey(new Rect(736, controlsY, 266, 27), "SAVE + RUN", !commandRunning && Terminal.Available && !Terminal.Busy)) _ = RunScript();
        }
    }
}
