using System;

namespace Codebreaker
{
    /// <summary>Commands for the fictional local signal network; never touches host networking.</summary>
    public static class StationCommands
    {
        public static string Help => DeskCommands.Help(false);

        public static bool TryExecute(string input, MissionSimulation mission, out string output)
        {
            output = "";
            if (string.Equals((input ?? "").Trim(), "power", StringComparison.OrdinalIgnoreCase))
            { output = mission.Power.Report; return true; }
            if (TunnelCommands.TryExecute(input, mission, false, out output)) return true;
            var args = (input ?? "").Trim().ToLowerInvariant()
                .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (args.Length == 0 || (args[0] != "net" && args[0] != "sniff" && args[0] != "mitm")) return false;
            if (args.Length == 2 && args[1] == "help") { output = Help; return true; }
            if (!mission.Powered) { output = "Station offline. Power the terminal first."; return true; }
            if (args[0] == "net" && (args.Length == 1 || (args.Length == 2 && args[1] == "status")))
            {
                output = "LINK " + (mission.CableConnected ? "UP" : "DOWN") + " / RELAY " +
                    (mission.RelayEstablished ? "INSERTED" : "BYPASSED") + " / RECORD " + (mission.Listening ? "ON" : "OFF") +
                    "\n" + MissionSimulation.ChannelName(mission.TunedChannel) + "\n" +
                    "ENDPOINT TRUST " + (mission.TunnelTrusted ? "READY" : "INCOMPLETE / tunnel inspect") + "\n" +
                    mission.Captured.Count + " captured / " + mission.PendingPackets + " held for delivery\n" + mission.Power.Status;
                return true;
            }
            if (args[0] == "net" && args.Length == 2 && args[1] == "scan")
            {
                output = NetworkMap.Scan + "\n\n" + mission.SessionBriefing;
                return true;
            }
            if (CaptureCommands.TryExecute(args, mission, false, out output)) return true;
            if (mission.Outcome != MissionOutcome.Active)
            { output = "Operation closed. Captures and scripts remain available."; return true; }
            if (args[0] == "net" && (args.Length == 3 || args.Length == 4) && (args[1] == "connect" || args[1] == "tune"))
            {
                if (!NetworkMap.TryCircuit(args[2], out var channel, out output)) return true;
                if (args.Length == 4 && !NetworkMap.TryPair(args[2], args[3], out channel))
                { output = "Choose two different network host IPs from net scan."; return true; }
                if (args[1] == "tune" && !mission.CableConnected)
                { output = "Link down. Use net connect " + args[2] + "."; return true; }
                mission.Tune(channel);
                if (args[1] == "connect") mission.ConnectCable();
                output = "LINK UP / " + MissionSimulation.ChannelName(channel) +
                    "\n" + (mission.RelayEstablished ? "Relay remains inserted." :
                        "Not yet intercepting. Use tunnel inspect to check endpoint trust.");
                return true;
            }
            if (args[0] == "mitm" && args.Length == 3)
            {
                var sender = NetworkMap.First(mission.TunedChannel);
                var second = NetworkMap.Second(mission.TunedChannel);
                if (!NetworkMap.MatchesPair(mission.TunedChannel, args[1], args[2]))
                { output = "Those IPs are not the two peers on this circuit.\nUse: mitm " + sender.Address + " " + second.Address; return true; }
                if (mission.CableConnected && !mission.TunnelTrusted)
                { output = "HANDSHAKE REJECTED\nBoth endpoints must trust CODEBREAKER.\nNo payload exposed; the direct tunnel continues.\nT-02 endpoint maintenance: tunnel inspect"; return true; }
                output = mission.EstablishRelay(out var reason) ? sender.Address + " <-> " + NetworkMap.CodebreakerAddress + " <-> " + second.Address + "\n" +
                    "Two authenticated tunnel legs.\n" + (mission.Listening ? "Recording inner cipher messages in BOTH directions.\n" :
                    "Recording paused; use sniff to resume.\n") +
                    (mission.Forwarding ? "Forwarding delivery." : "Holding delivery.") + "\nInner cipher still needs analysis." :
                    reason;
                return true;
            }
            if (args[0] == "mitm" && args.Length == 2 && args[1] == "stop")
            { mission.RemoveRelay(); output = "Proxy removed. Direct tunnel restored; held traffic released once.\nEndpoint trust remains; use tunnel revoke to remove it."; return true; }
            if (args[0] == "mitm" && args.Length == 2 && (args[1] == "hold" || args[1] == "forward"))
            {
                bool forward = args[1] == "forward";
                output = mission.SetForwarding(forward) ? (forward ? "Forwarding. Queued messages delivered." :
                    "Holding traffic. Recipients will not receive new messages on this circuit until mitm forward.") : "Insert a relay first.";
                return true;
            }
            if (args[0] == "net" && args.Length == 2 && args[1] == "disconnect")
            { mission.DisconnectCable(); output = "Link down. Relay bypassed; held traffic released."; return true; }
            if (args[0] == "sniff" && args.Length == 1)
            { output = mission.SetListening(true, out var reason) ? "Recording resumed." : reason; return true; }
            if (args[0] == "sniff" && args.Length == 2 && args[1] == "stop")
            { mission.SetListening(false); output = "Recording paused. The relay's hold/forward setting is unchanged."; return true; }
            output = Help;
            return true;
        }
    }
}
