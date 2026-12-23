using System;
using System.Collections.Generic;
using System.Linq;

namespace Codebreaker
{
    public sealed class NetworkEndpoint
    {
        public string Id { get; }
        public string Address { get; }
        public string Callsign { get; }
        public string Site { get; }
        public string Label => Address + " / " + Callsign;
        public NetworkEndpoint(string id, string address, string callsign, string site)
        { Id = id; Address = address; Callsign = callsign; Site = site; }
    }

    /// <summary>The fictional address book. No host network is contacted.</summary>
    public static class NetworkMap
    {
        public const string HubAddress = "10.44.0.1", FalconAddress = "10.44.0.10",
            WolfAddress = "10.44.0.20", SupplyAddress = "10.44.0.30", HarborAddress = "10.44.0.40",
            CodebreakerAddress = "10.44.0.254";
        public static readonly NetworkEndpoint Hub = new NetworkEndpoint("hub", HubAddress, "MAIN PORT", "Westhaven HQ");
        public static readonly NetworkEndpoint Falcon = new NetworkEndpoint("falcon", FalconAddress, "FALCON", "Falcon Command Post");
        public static readonly NetworkEndpoint Wolf = new NetworkEndpoint("wolf", WolfAddress, "WOLF", "East Ridge");
        public static readonly NetworkEndpoint Supply = new NetworkEndpoint("supply", SupplyAddress, "SUPPLY", "North Depot");
        public static readonly NetworkEndpoint Harbor = new NetworkEndpoint("harbor", HarborAddress, "HARBOR", "Ironport");
        public static readonly NetworkEndpoint Codebreaker = new NetworkEndpoint("codebreaker", CodebreakerAddress, "CODEBREAKER", "Signals desk");
        public static IReadOnlyList<NetworkEndpoint> EnemyHosts { get; } = Array.AsReadOnly(new[] { Falcon, Wolf, Supply, Harbor });
        public static IReadOnlyList<NetworkEndpoint> Hosts { get; } = Array.AsReadOnly(new[] { Hub, Falcon, Wolf, Supply, Harbor });
        public static IReadOnlyList<NetworkEndpoint> Endpoints { get; } = Array.AsReadOnly(new[] { Hub, Falcon, Wolf, Supply, Harbor, Codebreaker });
        private static readonly NetworkEndpoint[][] peers = {
            new[] { Falcon, Wolf }, new[] { Supply, Wolf }, new[] { Falcon, Supply },
            new[] { Falcon, Harbor }, new[] { Wolf, Harbor }, new[] { Supply, Harbor },
            new[] { Hub, Falcon }, new[] { Hub, Wolf }, new[] { Hub, Supply }, new[] { Hub, Harbor }
        };
        public static NetworkEndpoint First(RadioChannel channel) => peers[(int)channel][0];
        public static NetworkEndpoint Second(RadioChannel channel) => peers[(int)channel][1];
        public static NetworkEndpoint AtSite(string site) => Endpoints.FirstOrDefault(e => e.Site == site);
        public static NetworkEndpoint ByIdentity(string identity)
        {
            string name = (identity ?? "").Split('/')[0].Trim();
            return Endpoints.FirstOrDefault(e => string.Equals(e.Id, name, StringComparison.OrdinalIgnoreCase) || e.Address == name);
        }
        public static string Describe(string identity) => ByIdentity(identity)?.Label ?? identity;
        public static string Route(RadioChannel channel) => First(channel).Address + " <-> " + Second(channel).Address;
        public static string Scan => "ADDRESS       NODE         LOCATION\n" +
            string.Join("\n", Endpoints.Select(e => e.Address.PadRight(14) + e.Callsign.PadRight(13) + e.Site)) +
            "\n\nAll five network hosts can talk directly to each other.\nThe main port is not part of every conversation.\n" +
            "Enemy orders can use any pair of the four enemy hosts, in either direction.\n" +
            "R-01: net connect <host-ip> listens to all its peers.\n" +
            "sniff records source/destination IPs and timing; it does not decrypt messages.\n" +
            "T-02: net connect <host-ip> <peer-ip> chooses the observed circuit.\nTraffic continues when recording stops.";

        public static bool TryHost(string address, out NetworkEndpoint host, out string error)
        {
            host = Hosts.FirstOrDefault(e => e.Address == address);
            error = host != null ? "" : address == CodebreakerAddress ?
                "That is your local proxy. Choose a network host from net scan." :
                "Unknown destination IP. Read the wall map or net scan.";
            return host != null;
        }
        public static bool TryCircuit(string address, out RadioChannel channel, out string error)
        {
            channel = address == SupplyAddress ? RadioChannel.Logistics :
                address == HubAddress || address == HarborAddress ? RadioChannel.HubHarbor : RadioChannel.Command;
            return TryHost(address, out _, out error);
        }
        public static bool TryPair(string a, string b, out RadioChannel channel)
        {
            for (int i = 0; i < peers.Length; i++)
                if (MatchesPair((RadioChannel)i, a, b)) { channel = (RadioChannel)i; return true; }
            channel = RadioChannel.Command; return false;
        }
        public static bool TryEndpoint(RadioChannel channel, string address, out NetworkEndpoint endpoint)
        {
            endpoint = address == First(channel).Address ? First(channel) : address == Second(channel).Address ? Second(channel) : null;
            return endpoint != null;
        }
        public static bool MatchesPair(RadioChannel channel, string a, string b) =>
            (a == First(channel).Address && b == Second(channel).Address) || (b == First(channel).Address && a == Second(channel).Address);
    }
}
