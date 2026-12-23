using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        /// <summary>Opt-in player smoke test. No effect on ordinary gameplay.</summary>
        private IEnumerator SmokeSequence()
        {
            if (modeledRoom != null) { yield return ModeledOfficeSmoke(); yield break; }
            if (signalsRoom != null) { yield return RoomSmokeSequence(); yield break; }
            Application.runInBackground = true;
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
            Directory.CreateDirectory(directory);
            yield return new WaitForSecondsRealtime(1);
            yield return CaptureFrame(directory, "00-bunker");
            stationOpen = true;
            yield return CaptureFrame(directory, "01-connect");
            Page = GamePage.Network;
            StationCommands.TryExecute("net connect 10.44.0.10", Mission, out var connection);
            AppendOutput(connection);
            Page = GamePage.Intercept;
            yield return CaptureFrame(directory, "02-link-established");
            StationCommands.TryExecute("tunnel trust 10.44.0.10", Mission, out _);
            StationCommands.TryExecute("tunnel trust 10.44.0.20", Mission, out _);
            StationCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", Mission, out var relay);
            AppendOutput(relay);
            Mission.Advance(14);
            Mission.Paused = true;
            if (bunker != null) { collectedPackets = Mission.Captured.Count; SelectPacket(Mission.Captured[0]); calibrated = true; }
            yield return CaptureFrame(directory, "03-intercept");
            Page = GamePage.Workbench;
            activeStation = StationKind.Cipher;
            cipherKey = Mission.Shift;
            yield return CaptureFrame(directory, "04-cipher-dial");
            script = TerminalRuntime.StarterScript.Replace("SHIFT = None","SHIFT = "+Mission.Shift);
            scriptOpen = true;
            yield return new WaitUntil(() => !Terminal.Busy);
            var run = RunScript();
            yield return new WaitUntil(() => run.IsCompleted);
            yield return CaptureFrame(directory, "05-python");
            command = "python3 scripts/crack.py | grep 'ATTACK ALDER'";
            var filtered = RunCommand();
            yield return new WaitUntil(() => filtered.IsCompleted);
            if (!terminalOutput.Contains(MissionSimulation.OrderText))
            {
                Debug.LogError("CODEBREAKER_SMOKE_FAILED: Script did not recover the enemy order.");
                Application.Quit(2);
                yield break;
            }
            plaintext = MissionSimulation.OrderText;
            roomTarget = "Alder Bridge";
            roomAction = "Attack";
            roomTime = "0600";
            Page = GamePage.Command;
            activeStation = StationKind.Command;
            yield return CaptureFrame(directory, "06-evaluate");
            var report = Mission.Submit(new IntelligenceReport
            {
                Plaintext = plaintext, Target = roomTarget, EnemyAction = roomAction,
                Time = roomTime, Recommendation = "Reinforce crossing"
            });
            if (!report.Accepted || Mission.SessionNumber != 2)
            {
                Debug.LogError("CODEBREAKER_SMOKE_FAILED: Mission did not resolve successfully.");
                Application.Quit(3);
                yield break;
            }
            yield return CaptureFrame(directory, "07-outcome");
            File.WriteAllText(Path.Combine(directory, "smoke-result.txt"),
                "PASS\nReal Python decryption -> report evaluation -> allied reinforcement -> enemy retreat.\n");
            Debug.Log("CODEBREAKER_SMOKE_OK");
            Application.Quit(0);
        }

        private IEnumerator RoomSmokeSequence()
        {
            Application.runInBackground = true;
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
            Directory.CreateDirectory(directory);
            yield return new WaitForSecondsRealtime(1);
            yield return CaptureFrame(directory, "00-signals-room");
            FlipDeskPower(true);
            yield return new WaitForSecondsRealtime(2.5f);
            DeskCommands.TryExecute("net connect 10.44.0.10", Mission, true, out _);
            DeskCommands.TryExecute("sniff", Mission, true, out _);
            Mission.Advance(14);
            yield return CaptureFrame(directory, "01-receiver");
            SetRoomFocus(RoomFocus.Room);
            yield return new WaitForSecondsRealtime(.6f);
            FlipDeskPower(false);
            yield return new WaitForSecondsRealtime(2.5f);
            DeskCommands.TryExecute("net connect 10.44.0.10", Mission, false, out _);
            DeskCommands.TryExecute("tunnel trust 10.44.0.10", Mission, false, out _);
            DeskCommands.TryExecute("tunnel trust 10.44.0.20", Mission, false, out _);
            DeskCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", Mission, false, out _);
            DeskCommands.TryExecute("mitm hold", Mission, false, out _);
            Mission.Advance(45);
            if (!Mission.ReceiverListening || Mission.PendingPackets == 0)
            { Debug.LogError("CODEBREAKER_SMOKE_FAILED: independent receiver / held relay"); Application.Quit(2); yield break; }
            yield return CaptureFrame(directory, "02-interference");
            Mission.SetForwarding(true);
            Mission.Paused = true;
            yield return new WaitUntil(() => !receiverDesk.Runtime.Busy);
            receiverDesk.Runtime.SaveScript(TerminalRuntime.StarterScript.Replace("SHIFT = None","SHIFT = "+Mission.Shift));
            receiverDesk.Input = "python3 scripts/crack.py";
            var run = RunDeskCommand(receiverDesk, true);
            yield return new WaitUntil(() => run.IsCompleted);
            if (Terminal.ReadDecryption()?.Trim() != MissionSimulation.OrderText)
            { Debug.LogError("CODEBREAKER_SMOKE_FAILED: real Bash/Python"); Application.Quit(3); yield break; }
            SetRoomFocus(RoomFocus.Report);
            roomTarget = "Alder Bridge"; roomAction = "Attack"; roomTime = "0600";
            yield return CaptureFrame(directory, "03-dispatch");
            SubmitRoomReport();
            yield return CaptureFrame(directory, "04-reply");
            if (Mission.SessionNumber != 2)
            { Debug.LogError("CODEBREAKER_SMOKE_FAILED: dispatch"); Application.Quit(4); yield break; }
            File.WriteAllText(Path.Combine(directory,"smoke-result.txt"),"PASS\nIndependent receiver + held transmitter -> real Bash/Python -> stamped report -> victory.\n");
            Debug.Log("CODEBREAKER_SMOKE_OK");
            Application.Quit(0);
        }

        private static IEnumerator CaptureFrame(string directory, string name)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            Destroy(image);
        }
    }
}
