using System;

namespace Codebreaker
{
    public sealed partial class MissionSimulation
    {
        private readonly bool randomTraffic;
        private readonly Random trafficRandom;
        private readonly Random orderRandom;
        public RadioChannel SessionChannel { get; private set; } = RadioChannel.Command;
        public NetworkEndpoint SessionSender { get; private set; } = NetworkMap.Falcon;
        public NetworkEndpoint SessionRecipient { get; private set; } = NetworkMap.Wolf;
        public bool RequiresTrafficDiscovery => randomSessions;
        public string SessionBriefing => "SESSION " + SessionNumber + " / LISTENING LEAD\nMonitor " + SessionSender.Label +
            ". Identify its active peer from captured traffic.\nR-01: net connect " + SessionSender.Address +
            " then sniff. Inspect source and destination IPs in Packet Capture.\n" +
            "Stop R-01 recording, then connect T-02 to BOTH observed IPs. Use tunnel inspect for authorization steps.";

        private void ChooseSessionRoute()
        {
            if (!randomSessions) return;
            // Do not repeat the previous circuit. Both directions remain possible
            // across all six pairs; headquarters is not an enemy command source.
            RadioChannel previous = SessionChannel, channel;
            int from, to;
            do
            {
                from = orderRandom.Next(NetworkMap.EnemyHosts.Count);
                to = orderRandom.Next(NetworkMap.EnemyHosts.Count - 1);
                if (to >= from) to++;
                NetworkMap.TryPair(NetworkMap.EnemyHosts[from].Address, NetworkMap.EnemyHosts[to].Address, out channel);
            } while (SessionNumber > 1 && channel == previous);
            SessionSender = NetworkMap.EnemyHosts[from];
            SessionRecipient = NetworkMap.EnemyHosts[to];
            SessionChannel = channel;
            // An old relay must not silently follow a newly selected conversation.
            if (RelayEstablished) RemoveRelay();
        }

        private string Pick(params string[] choices) => choices[orderRandom.Next(choices.Length)];

        private string FormatOrder(NetworkEndpoint from, NetworkEndpoint to, string instruction, string detail, bool reply = false)
        {
            string heading = Pick(
                from.Callsign + " TO " + to.Callsign + ".",
                "FOR " + to.Callsign + ". FROM " + from.Callsign + ".",
                to.Callsign + ", THIS IS " + from.Callsign + ".",
                "PRIORITY SIGNAL. ADDRESSED TO " + to.Callsign + ".",
                "FIELD MESSAGE. ORIGIN " + from.Callsign + ".",
                "OPERATIONS NOTICE.");
            if (reply) heading += " " + Pick("ORDER RECEIVED.", "INSTRUCTIONS CONFIRMED.", "READ BACK FOLLOWS.", "ACKNOWLEDGED.");
            return orderRandom.Next(2) == 0 ? heading + " " + instruction + " " + detail :
                heading + " " + detail + " " + instruction;
        }

        private void VarySessionMessages(string positions, string approach, out string reply)
        {
            string instruction, detail;
            if (sessionAction == "Attack")
            {
                instruction = "ATTACK " + attackTarget.Name.ToUpperInvariant() + " AT " + SessionTime + ".";
                detail = Pick("ADVANCE FROM ", "ASSEMBLE AT ", "STAGING POINT: ") + approach.ToUpperInvariant() + ". " +
                    Pick("SECURE THE APPROACH ROADS.", "MOVE UNDER COVER UNTIL THE SIGNAL.",
                        "KEEP RESERVES BEHIND THE FIRST LINE.", "ESTABLISH A FORWARD OBSERVATION POST.");
            }
            else
            {
                instruction = "DEFEND " + positions + " AT " + SessionTime + ".";
                detail = Pick("ALL OTHER POSITIONS REMAIN UNGUARDED.", "LEAVE OTHER POSITIONS UNGUARDED.",
                    "NO GUARDS ASSIGNED TO OTHER POSITIONS.") + " " +
                    Pick("KEEP PATROLS WITHIN THE PERIMETER.", "HOLD UNTIL RELIEVED.", "CHECK FIELD TELEPHONES BEFORE THE DEADLINE.");
            }
            sessionOrder = FormatOrder(SessionSender, SessionRecipient, instruction, detail);
            reply = FormatOrder(SessionRecipient, SessionSender, instruction, detail, true);
        }

        private void QueueSessionTraffic(string reply)
        {
            QueueOrder(Elapsed + 2, SessionChannel, SessionSender.Id, SessionRecipient.Id, sessionOrder, 45);
            QueueOrder(Elapsed + 12, SessionChannel, SessionRecipient.Id, SessionSender.Id, reply, 45);
            int from = orderRandom.Next(NetworkMap.EnemyHosts.Count), to = orderRandom.Next(NetworkMap.EnemyHosts.Count - 1);
            if (to >= from) to++;
            var sender = NetworkMap.EnemyHosts[from]; var recipient = NetworkMap.EnemyHosts[to];
            NetworkMap.TryPair(sender.Address, recipient.Address, out var channel);
            string update = Pick("FUEL DELIVERY COMPLETE. RETURN EMPTY VEHICLES.", "MEDICAL STORES ACCOUNTED FOR. CHECK INVENTORY.",
                "LINE REPAIR CREW RETURNING. CONFIRM SIGNAL STRENGTH.", "RATIONS LOADED. AWAIT TRANSPORT CLEARANCE.");
            QueueOrder(Elapsed + 6, channel, sender.Id, recipient.Id, FormatOrder(sender, recipient, update, "ROUTINE REPORT."), 35);
            QueueOrder(Elapsed + 100, SessionChannel, SessionSender.Id, SessionRecipient.Id,
                FormatOrder(SessionSender, SessionRecipient, "CURRENT ORDERS REMAIN IN EFFECT.",
                    Pick("MAINTAIN RADIO DISCIPLINE.", "RETAIN CURRENT CIPHER SETTINGS.", "REPORT EQUIPMENT FAULTS THROUGH THE DUTY OPERATOR.")), 90);
        }

        public bool IsCurrentOrder(Transmission packet) => packet != null && packet.SessionNumber == SessionNumber &&
            packet.Channel == SessionChannel && packet.SenderAddress == SessionSender.Address &&
            packet.RecipientAddress == SessionRecipient.Address && MatchesCiphertext(sessionOrder,packet.Ciphertext);

        private void QueueAmbientTraffic()
        {
            if (!randomTraffic) return;
            var ambient = new ScheduledOrder { Ambient = true };
            ScheduleAmbient(ambient, Elapsed);
            orders.Add(ambient);
        }

        private void ScheduleAmbient(ScheduledOrder order, float after)
        {
            int from = trafficRandom.Next(NetworkMap.Hosts.Count);
            int to = trafficRandom.Next(NetworkMap.Hosts.Count - 1);
            if (to >= from) to++;
            var sender = NetworkMap.Hosts[from]; var recipient = NetworkMap.Hosts[to];
            NetworkMap.TryPair(sender.Address, recipient.Address, out order.Channel);
            order.Sender = sender.Id; order.Recipient = recipient.Id;
            order.Next = after + trafficRandom.Next(3, 10);
            string[] updates = {
                "RADIO CHECK. SIGNAL CLEAR. CONFIRM RECEIPT.",
                "WEATHER REPORT. LOW CLOUD. VISIBILITY LIMITED.",
                "ROUTINE STORES REPORT. RATIONS AND MEDICAL SUPPLIES ACCOUNTED FOR.",
                "LINE INSPECTION COMPLETE. CREW RETURNING TO STATION.",
                "TRANSPORT UPDATE. FREIGHT UNLOADING. NEXT REPORT TO FOLLOW.",
                "PATROL CHECK IN. NO CHANGE AT OBSERVATION POST."
            };
            order.Plaintext = sender.Callsign + " TO " + recipient.Callsign + ". " +
                updates[trafficRandom.Next(updates.Length)] + " SIGNAL " + nextId.ToString("000") + ".";
        }
    }
}
