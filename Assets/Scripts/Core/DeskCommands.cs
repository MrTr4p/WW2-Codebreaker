using System;

namespace Codebreaker
{
    /// <summary>Two independent fictional network interfaces over one mission clock.</summary>
    public static class DeskCommands
    {
        public static string Help(bool receiver) =>
            "campaign                  timer, cities and last result\n" +
            "briefing                  current listening lead and capture steps\n" +
            "power                     shared load and action costs\n" +
            "10 power total: PC 1, listening 7, Python/Bash 5, proxy 1.\nStop sniff before computing or running Bash/Python.\n" +
            "Read IPs on the wall map or use net scan.\n" +
            "net scan                  list nodes and circuits\n" +
            "net connect <host-ip>     R-01: monitor the host in briefing\n" +
            "net connect <ip> <peer>    choose any pair on T-02\n" +
            "sniff list / snapshot     inspect / save capture; traffic continues\n" +
            "tunnel inspect            check route and trust\n" +
            (receiver ? "sniff / sniff stop        record / stop metadata\n" :
                "tunnel trust <ip>         authorize each of the two observed peers\n" +
                "mitm <ip> <peer-ip>       insert trusted proxy\nmitm hold / mitm forward  hold / release delivery\nmitm stop                 remove proxy, drain queue\n" +
                "sniff / sniff stop        record / stop payloads\n" +
                "tunnel revoke <ip>        revoke trust and proxy\n") +
            "net / net disconnect      status / disconnect\n" +
            "cat network-map.txt       address book\n" +
            "ls captures               shared captured files\n" +
            "python3 scripts/crack.py   apply your SHIFT variable\n" +
            "python3 scripts/methods.py apply your trial for any of ten methods\n" +
            "evidence                  current session field clues\n" +
            "new-operation confirm <method or all>  fresh campaign\n" +
            "Save evidence: notes/decrypted.txt. File a report.\n" +
            "exit                      step back; keep running";

        public static bool TryExecute(string input, MissionSimulation mission, bool receiver, out string output)
        {
            output = "";
            string[] args = (input ?? "").Trim().ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (args.Length == 0) return false;
            if (args[0] == "campaign") { output = mission.CampaignStatus+"\n"+mission.CommanderMessage+"\n\n"+mission.SessionBriefing; return true; }
            if (args[0] == "briefing") { output = mission.SessionBriefing; return true; }
            if (args[0] == "help") { output = Help(receiver); return true; }
            if (args[0] == "evidence") { output = mission.CipherEvidence; return true; }
            if (args[0] == "power") { output = mission.Power.Report; return true; }
            if (TunnelCommands.TryExecute(input, mission, receiver, out output)) return true;
            if (args[0] != "net" && args[0] != "sniff" && args[0] != "mitm") return false;
            if (!receiver) return StationCommands.TryExecute(input, mission, out output);
            if (!mission.ReceiverPowered) { output = "Receiver offline. Flip its physical power switch."; return true; }
            if (args[0] == "mitm") { output = "This is the passive receiver. Use the right-hand interference computer for mitm."; return true; }
            if (args[0] == "net" && (args.Length == 1 || (args.Length == 2 && args[1] == "status")))
            {
                output = "RECEIVER / LINK " + (mission.ReceiverConnected ? "UP" : "DOWN") +
                    " / LISTEN " + (mission.ReceiverListening ? "LIVE" : "STOPPED") + "\n" +
                    (mission.ReceiverAddress == null ? MissionSimulation.ChannelName(mission.ReceiverChannel) : mission.ReceiverAddress + " / ALL PEERS") + "\n" +
                    mission.TunnelCaptures.Count + " encrypted envelopes / " + mission.Captured.Count + " shared proxy payloads.\nTransmitter: " +
                    (mission.RelayEstablished ? (mission.Forwarding ? "forwarding" : "holding " + mission.PendingPackets) : "bypassed") + "\n" + mission.Power.Status;
                return true;
            }
            if (args.Length == 2 && args[0] == "net" && args[1] == "scan")
            {
                output = NetworkMap.Scan + "\n\n" + mission.SessionBriefing;
                return true;
            }
            if (CaptureCommands.TryExecute(args, mission, true, out output)) return true;
            if (mission.Outcome != MissionOutcome.Active) { output = "Operation closed. Captures remain available."; return true; }
            if (args.Length == 2 && args[0] == "net" && args[1] == "disconnect")
            { mission.DisconnectReceiver(); output = "Receiver disconnected. The other computer is unchanged."; return true; }
            if (args.Length == 3 && args[0] == "net" && (args[1] == "connect" || args[1] == "tune"))
            {
                if (!NetworkMap.TryCircuit(args[2], out var channel, out output)) return true;
                if (args[1] == "tune" && !mission.ReceiverConnected)
                { output = "Link down. Use net connect first."; return true; }
                mission.ConnectReceiver(args[2]);
                output = "LINK UP / " + args[2] + " / ALL PEERS\n" +
                    (mission.ReceiverListening ? "Receiver continues listening." : "Type sniff to start background listening.");
                return true;
            }
            if (args[0] == "sniff" && (args.Length == 1 || (args.Length == 2 && args[1] == "stop")))
            {
                bool start = args.Length == 1;
                output = mission.SetReceiverListening(start, out var reason) ? (start ?
                    "LISTENING in background. Encrypted envelopes: captures/tunnel_*.meta.txt.\nNo inner payload is visible here. Use the trusted T-02 proxy to obtain cipher text." : "Receiver stopped. The interference computer is unchanged.") :
                    reason;
                return true;
            }
            output = Help(true);
            return true;
        }
    }
}
