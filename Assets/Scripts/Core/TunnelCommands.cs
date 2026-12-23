using System;

namespace Codebreaker
{
    /// <summary>Simulated endpoint administration; never invokes a host network tool.</summary>
    public static class TunnelCommands
    {
        public const string Help =
            "tunnel inspect            check route and trust\n" +
            "tunnel trust <ip>         authorize each observed peer\n" +
            "tunnel revoke <ip>        revoke endpoint trust\n" +
            "First choose the observed pair: net connect <ip> <peer-ip>.\n" +
            "T-02 has endpoint maintenance access.\n" +
            "Use IPs from the wall map or net scan.\n" +
            "R-01 records metadata only, even with a proxy.\n" +
            "The proxy exposes the inner cipher for analysis.";

        public static bool TryExecute(string input, MissionSimulation mission, bool receiver, out string output)
        {
            output = "";
            var args = (input ?? "").Trim().ToLowerInvariant()
                .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (args.Length == 0 || args[0] != "tunnel") return false;
            if (args.Length == 2 && args[1] == "help") { output = Help; return true; }
            if (!(receiver ? mission.ReceiverPowered : mission.Powered))
            { output = "Computer offline. Connect power and use its switch."; return true; }
            if (!(receiver ? mission.ReceiverConnected : mission.CableConnected))
            { output = "No link. Use net scan to find a remote peer,\nthen net connect <peer-ip>."; return true; }
            var channel = receiver ? mission.ReceiverChannel : mission.TunedChannel;
            var first = NetworkMap.First(channel);
            var second = NetworkMap.Second(channel);
            if (args.Length == 2 && args[1] == "inspect")
            {
                if (receiver && mission.ReceiverAddress != null)
                {
                    output = "HOST LISTENER / " + mission.ReceiverAddress + " / ALL PEERS\n" +
                        "Bidirectional authenticated tunnels with:\n";
                    foreach (var peer in NetworkMap.Hosts)
                        if (peer.Address != mission.ReceiverAddress) output += peer.Label + "\n";
                    output += "R-01 sees encrypted envelopes only.\nFiles: captures/tunnel_*.meta.txt\nOpen Packet Capture to inspect recorded packets or save a snapshot.\nTraffic continues when recording stops.";
                    return true;
                }
                bool relay = mission.Powered && mission.CableConnected && mission.RelayEstablished && mission.TunedChannel == channel;
                output = "AUTHENTICATED TUNNEL / " + channel.ToString().ToUpperInvariant() + "\n" +
                    first.Address + (relay ? " <-> " + NetworkMap.CodebreakerAddress + " <-> " : " <-> ") + second.Address + "\n" +
                    "PROXY: " + NetworkMap.Codebreaker.Label + "\n" +
                    first.Label + ": " + (mission.EndpointTrust(channel, first.Id) ? "TRUSTED" : "REJECTED") + "\n" +
                    second.Label + ": " + (mission.EndpointTrust(channel, second.Id) ? "TRUSTED" : "REJECTED") + "\n" +
                    (receiver ? "R-01 sees encrypted envelopes only.\nFiles: captures/tunnel_*.meta.txt\n" :
                    "T-02: exercise maintenance access at both endpoints.\n") +
                    (relay ? "Two tunnel legs through the proxy.\nThe inner cipher still needs analysis." :
                        "T-02 commands, one per line:\ntunnel trust " + first.Address + "\ntunnel trust " + second.Address + "\nmitm " + first.Address + " " + second.Address);
                return true;
            }
            if (args.Length == 3 && (args[1] == "trust" || args[1] == "revoke"))
            {
                if (receiver) { output = "R-01 is passive. Endpoint maintenance is available only on T-02."; return true; }
                if (mission.Outcome != MissionOutcome.Active) { output = "Operation closed. Endpoint trust cannot change."; return true; }
                if (!NetworkMap.TryEndpoint(channel, args[2], out var endpoint))
                { output = "IP is not a peer on this circuit.\nUse " + first.Address + " or " + second.Address + "."; return true; }
                bool trusted = args[1] == "trust";
                mission.SetEndpointTrust(endpoint.Id, trusted);
                output = trusted ? endpoint.Label + " trusts CODEBREAKER.\n" +
                    (mission.RelayEstablished ? "Relay active; hold/record settings are unchanged." : mission.TunnelTrusted ?
                    "Both endpoints ready. Insert proxy:\nmitm " + first.Address + " " + second.Address : "The other endpoint must also trust CODEBREAKER.\nUse tunnel inspect.") :
                    "Trust revoked. Proxy removed; queued messages released once.\nR-01 continues listening to encrypted envelopes.";
                return true;
            }
            output = Help;
            return true;
        }
    }
}
