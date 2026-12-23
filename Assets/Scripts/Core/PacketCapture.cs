using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Codebreaker
{
    // A capture is evidence at a specific instant; later routing changes cannot rewrite it.
    public sealed class CapturedFrame
    {
        public readonly int Id, SessionNumber;
        public readonly float SentAt;
        public readonly string Source, Destination, Payload;
        public readonly bool Passive;
        public string Layer=>Passive?"TUNNEL":"INNER CIPHER";
        public CapturedFrame(Transmission packet, bool passive)
        {
            Id = packet.Id; SessionNumber = packet.SessionNumber; SentAt = packet.SentAt;
            Source = packet.SenderAddress; Destination = packet.RecipientAddress;
            Passive = passive; Payload = passive ? null : packet.Ciphertext;
        }
        public string Summary => Id.ToString("0000") + "  " + SentAt.ToString("0000.0", CultureInfo.InvariantCulture) +
            "  " + Source.PadRight(14) + " > " + Destination.PadRight(14) + "  " + Layer;
    }
    public sealed class CaptureSnapshot
    {
        public readonly int Number;
        public readonly float TakenAt;
        public readonly bool Passive;
        public readonly IReadOnlyList<CapturedFrame> Frames;
        public string FileName => "snapshot-" + Number.ToString("000") + ".txt";
        public CaptureSnapshot(int number, float takenAt, bool passive, IEnumerable<CapturedFrame> frames)
        { Number = number; TakenAt = takenAt; Passive = passive; Frames = Array.AsReadOnly(frames.ToArray()); }
        public string Text => "CAPTURE SNAPSHOT / " + (Passive ? "R-01" : "T-02") + " / MISSION SECONDS " +
            TakenAt.ToString("0.0", CultureInfo.InvariantCulture) + "\nTraffic continues independently of this saved capture.\n\n" +
            string.Join("\n\n", Frames.Select(f => "SESSION " + f.SessionNumber + " / " + f.Summary + "\n" +
                (f.Payload ?? "Encrypted tunnel envelope. Payload unavailable to passive receiver."))) + "\n";
    }
    public sealed partial class MissionSimulation
    {
        private readonly List<CapturedFrame> captureHistory = new List<CapturedFrame>();
        public IReadOnlyList<CapturedFrame> CaptureHistory => captureHistory.AsReadOnly();
        private int snapshotNumber;
        public event Action<CaptureSnapshot> SnapshotTaken;
        public CaptureSnapshot TakeSnapshot(bool passive)
        {
            var snapshot = new CaptureSnapshot(++snapshotNumber, Elapsed, passive, captureHistory.Where(f => f.Passive == passive));
            SnapshotTaken?.Invoke(snapshot);
            return snapshot;
        }
    }
    public static class CaptureCommands
    {
        public static bool TryExecute(string[] args, MissionSimulation mission, bool passive, out string output)
        {
            output = "";
            if (args.Length != 2 || args[0] != "sniff") return false;
            if (args[1] == "snapshot")
            {
                var snapshot = mission.TakeSnapshot(passive);
                output = "Saved captures/" + snapshot.FileName + " / " + snapshot.Frames.Count + " packets.\nNetwork traffic continues. Recorder " +
                    ((passive ? mission.ReceiverListening : mission.Listening) ? "ON" : "OFF") + ". Use sniff / sniff stop to control recording.";
                return true;
            }
            if (args[1] != "list") return false;
            var frames = mission.CaptureHistory.Where(f => f.Passive == passive).ToArray();
            output = frames.Length == 0 ? "No packets recorded yet. Network traffic continues; connect and sniff to capture future packets." :
                "NO.   SECONDS  SOURCE           DESTINATION      LAYER\n" + string.Join("\n", frames.Skip(Math.Max(0, frames.Length - 16)).Select(f => f.Summary));
            return true;
        }
    }
}
