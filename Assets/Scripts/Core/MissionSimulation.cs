using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Codebreaker
{
    public enum RadioChannel { Command, Logistics, FalconSupply, FalconHarbor, WolfHarbor, SupplyHarbor, HubFalcon, HubWolf, HubSupply, HubHarbor }
    public enum MissionOutcome { Active, Success, Failure }
    public enum Allegiance { Allied, Enemy, Contested }
    public enum OperationCipher { Caesar, Vigenere, Transposition, Atbash, RailFence = 5, Affine, Substitution, Playfair, Xor, Aes }

    // A passive capture deliberately has no reference to the inner message.
    // This models visibility, not a real TLS/SSH implementation.
    public sealed class TunnelObservation
    {
        public int Id;
        public int SessionNumber;
        public float SentAt;
        public string Sender, Recipient;
        public string SenderAddress => NetworkMap.ByIdentity(Sender)?.Address ?? "";
        public string RecipientAddress => NetworkMap.ByIdentity(Recipient)?.Address ?? "";
        public RadioChannel Channel;
        public string FileName => $"tunnel_{Id:000}.meta.txt";
    }

    public sealed class Transmission
    {
        public int Id;
        public int SessionNumber;
        public float SentAt;
        public string Sender;
        public string Recipient;
        public string SenderAddress => NetworkMap.ByIdentity(Sender)?.Address ?? "";
        public string RecipientAddress => NetworkMap.ByIdentity(Recipient)?.Address ?? "";
        public string Ciphertext;
        public string Evidence;
        public string KnownText, KnownCipher;
        public OperationCipher Cipher;
        public RadioChannel Channel;
        public bool Intercepted;
        public bool Forwarded;
        public bool RelayRecorded;
        public string FileName => $"intercept_{Id:000}.txt";
    }

    public sealed class BattlefieldSite
    {
        public string Name;
        public string Callsign;
        public Allegiance Owner;
        public string Activity;
        public readonly Allegiance HomeOwner;

        public BattlefieldSite(string name, string callsign, Allegiance owner, string activity)
        { Name = name; Callsign = callsign; Owner = HomeOwner = owner; Activity = activity; }
    }

    public sealed class IntelligenceReport
    {
        public string Plaintext;
        public string Target;
        public string EnemyAction;
        public string Time;
        public string Recommendation;
    }

    public sealed class ReportAssessment
    {
        public bool Accepted;
        public string Message;
    }

    /// <summary>
    /// Independent mission rules. Future AI adapters can supply orders through QueueOrder;
    /// traffic visibility, deadlines and world actions remain owned by the simulation.
    /// </summary>
    public sealed partial class MissionSimulation
    {
        public const float Deadline = 480f;
        public PowerBudget Power { get; } = new PowerBudget();
        public const string TargetName = "Alder Bridge";
        public const string OrderText =
            "FALCON TO WOLF. ATTACK ALDER BRIDGE AT 0600. ADVANCE FROM EAST RIDGE. HOLD THE CROSSING.";
        public const string ReplyText =
            "WOLF TO FALCON. ORDER RECEIVED. TWO PLATOONS READY AT EAST RIDGE. AWAITING 0600.";
        public bool ComputerPlaced { get; private set; }
        public bool Powered { get; private set; }
        public bool CableConnected { get; private set; }
        public bool Listening { get; private set; }
        public bool RelayEstablished { get; private set; }
        public bool Forwarding { get; private set; } = true;
        // The passive receiver is a separate physical computer. Its lifecycle must
        // never be affected by the transmitter's power, tuning or relay commands.
        public bool ReceiverPowered { get; private set; }
        public bool ReceiverConnected { get; private set; }
        public bool ReceiverListening { get; private set; }
        public RadioChannel ReceiverChannel { get; private set; }
        public string ReceiverAddress { get; private set; }
        public bool Started { get; private set; }
        public bool Paused { get; set; }
        public float Elapsed { get; private set; }
        public RadioChannel TunedChannel { get; private set; }
        public MissionOutcome Outcome { get; private set; }
        public string CommanderMessage { get; private set; } =
            "Lieutenant, protect our twelve cities and capture all four enemy strongholds. Follow each session's listening lead; decode the order before its timer expires.";
        public string ResultTitle { get; private set; }
        public int Shift { get; }
        private OperationCipher cipher;
        private readonly OperationCipher initialCipher;
        private readonly bool rotateCiphers;
        private readonly int cipherSeed;
        private CipherPuzzle puzzle;
        public OperationCipher CurrentCipher => cipher;
        public string CipherEvidence => puzzle.Evidence;
        private readonly string keyword;
        private readonly int[] columnOrder;
        public int MissedPackets { get; private set; }
        public List<Transmission> Captured { get; } = new List<Transmission>();
        public List<Transmission> Delivered { get; } = new List<Transmission>();
        public List<TunnelObservation> TunnelCaptures { get; } = new List<TunnelObservation>();
        public bool TunnelTrusted => EndpointTrust(TunedChannel, FirstEndpoint(TunedChannel)) && EndpointTrust(TunedChannel, NetworkMap.Second(TunedChannel).Id);
        public int PendingPackets => heldPackets.Count;
        public List<string> Journal { get; } = new List<string>();
        public List<BattlefieldSite> Sites { get; } = CreateCampaignSites();
        public event Action<Transmission> PacketCaptured;
        public event Action<TunnelObservation> TunnelObserved;
        public event Action Changed;
        private readonly List<ScheduledOrder> orders = new List<ScheduledOrder>();
        private readonly List<Transmission> heldPackets = new List<Transmission>();
        private int nextId = 1;
        private readonly HashSet<string> trustedEndpoints = new HashSet<string>();

        public static string FirstEndpoint(RadioChannel channel) => NetworkMap.First(channel).Id;
        private static string TrustKey(RadioChannel channel, string endpoint) => channel + ":" + endpoint;
        public bool EndpointTrust(RadioChannel channel, string endpoint) => trustedEndpoints.Contains(TrustKey(channel, endpoint));

        // The exercise grants T-02 a maintenance console at the simulated endpoints.
        // Trust cannot be granted by the passive receiver or by merely joining a link.
        public bool SetEndpointTrust(string endpoint, bool trusted)
        {
            if (!Powered || !CableConnected || Outcome != MissionOutcome.Active ||
                (endpoint != FirstEndpoint(TunedChannel) && endpoint != NetworkMap.Second(TunedChannel).Id)) return false;
            string key = TrustKey(TunedChannel, endpoint);
            if (trusted) trustedEndpoints.Add(key);
            else
            {
                trustedEndpoints.Remove(key);
                RemoveRelay();
            }
            Log(NetworkMap.Describe(endpoint) + (trusted ? " trusts CODEBREAKER on this circuit (exercise maintenance console)." :
                " revoked CODEBREAKER. Direct authenticated route restored; held traffic released."));
            return true;
        }

        public bool RemoveRelay()
        {
            if (!Powered || Outcome != MissionOutcome.Active) return false;
            FlushRelay();
            RelayEstablished = Listening = false;
            Power.Stop(1, PowerActivity.Relay | PowerActivity.Listening);
            Forwarding = true;
            Changed?.Invoke();
            return true;
        }

        private sealed class ScheduledOrder
        {
            public float Next;
            public RadioChannel Channel;
            public string Sender, Recipient, Plaintext;
            public float Repeat;
            public bool Ambient;
        }

        public MissionSimulation(int shift = 7, OperationCipher cipher = OperationCipher.Caesar,
            string keyword = "OAK", int[] columnOrder = null, float sessionDuration = Deadline, int randomSeed = 1944,
            bool randomOpening = false, bool randomSessions = false, bool randomTraffic = false, bool rotateCiphers = false)
        {
            Shift = ((shift % 26) + 26) % 26;
            this.cipher = cipher;
            initialCipher=cipher;this.rotateCiphers=rotateCiphers;cipherSeed=randomSeed;
            this.keyword = keyword;
            this.columnOrder = (int[])(columnOrder ?? new[] { 2, 0, 3, 1 }).Clone();
            new CipherPuzzle(cipher,randomSeed,Shift,keyword,this.columnOrder).Encrypt("VALIDATE");
            if (float.IsNaN(sessionDuration) || float.IsInfinity(sessionDuration) || sessionDuration <= 0)
                throw new ArgumentOutOfRangeException(nameof(sessionDuration));
            baseSessionDuration = sessionDuration;
            campaignRandom = new Random(randomSeed);
            this.randomOpening = randomOpening;
            this.randomSessions = randomSessions;
            this.randomTraffic = randomTraffic;
            trafficRandom = new Random(randomSeed ^ 0x54415246);
            orderRandom = new Random(randomSeed ^ 0x4F524452);
            BeginSession();
            Log("Secure-tunnel exercise. Inspect the circuit and use endpoint maintenance access before inserting CODEBREAKER.");
        }

        private string Encrypt(string text)
        {
            return puzzle.Encrypt(text);
        }

        public void QueueOrder(float at, RadioChannel channel, string sender, string recipient,
            string plaintext, float repeat = 0)
        {
            orders.Add(new ScheduledOrder
            { Next = at, Channel = channel, Sender = sender, Recipient = recipient, Plaintext = plaintext, Repeat = repeat });
        }

        public bool PlaceComputer()
        {
            if (ComputerPlaced) return false;
            if (!Power.TrySetPowered(1, true, out var reason)) { Log(reason); return false; }
            ComputerPlaced = true;
            Powered = true;
            Log("M-41 terminal installed. Power supply stable.");
            return true;
        }

        public void ToggleReceiverPower()
        {
            if (!Power.TrySetPowered(0, !ReceiverPowered, out var reason)) { Log(reason); return; }
            ReceiverPowered = !ReceiverPowered;
            if (!ReceiverPowered) ReceiverConnected = ReceiverListening = false;
            Log(ReceiverPowered ? "Receiver powered on." : "Receiver off. Transmitter remains independent.");
        }

        public bool ConnectReceiver(RadioChannel channel)
        {
            if (!ReceiverPowered || Outcome != MissionOutcome.Active) return false;
            if (!ReceiverConnected || ReceiverChannel != channel) SetReceiverListening(false);
            ReceiverChannel = channel;
            ReceiverAddress = null;
            ReceiverConnected = true;
            Log("Passive receiver connected to " + ChannelName(channel) + ".");
            return true;
        }

        public bool ConnectReceiver(string address)
        {
            if (!NetworkMap.TryCircuit(address, out var channel, out _) || !ReceiverPowered || Outcome != MissionOutcome.Active) return false;
            if (!ReceiverConnected || ReceiverAddress != address) SetReceiverListening(false);
            ReceiverChannel = channel; ReceiverAddress = address; ReceiverConnected = true;
            Log("Passive receiver connected to " + address + " / all peers.");
            return true;
        }

        public void DisconnectReceiver()
        {
            ReceiverConnected = ReceiverListening = false;
            Power.Stop(0, PowerActivity.Listening);
            Log("Passive receiver disconnected. Transmitter circuit unchanged.");
        }

        public bool SetReceiverListening(bool enabled) => SetReceiverListening(enabled, out _);
        public bool SetReceiverListening(bool enabled, out string reason)
        {
            reason = "No active receiver link. Run net connect " + SessionSender.Address + " first (see briefing).";
            if (enabled && (!ReceiverPowered || !ReceiverConnected || Outcome != MissionOutcome.Active)) return false;
            if (enabled && !Power.TryStart(0, PowerActivity.Listening, out reason)) return false;
            if (!enabled) Power.Stop(0, PowerActivity.Listening);
            reason = "";
            ReceiverListening = enabled;
            if (enabled) Started = true;
            Changed?.Invoke();
            return true;
        }

        public void TogglePower()
        {
            if (!ComputerPlaced) return;
            if (!Power.TrySetPowered(1, !Powered, out var reason)) { Log(reason); return; }
            Powered = !Powered;
            if (!Powered) { FlushRelay(); Listening = false; RelayEstablished = false; }
            Log(Powered ? "Terminal powered on. Resume capture at the receiver." : "Terminal powered off. Capture stopped.");
        }

        public bool ConnectCable()
        {
            if (!Powered || Outcome != MissionOutcome.Active) return false;
            CableConnected = true;
            Log("Link established on " + ChannelName(TunedChannel) + ". Insert the relay to intercept traffic.");
            return true;
        }

        public bool EstablishRelay() => EstablishRelay(out _);
        public bool EstablishRelay(out string reason)
        {
            reason = "No active trusted link. Connect to the circuit and authorize both endpoints first.";
            if (!Powered || !CableConnected || !TunnelTrusted || Outcome != MissionOutcome.Active) return false;
            reason = "";
            if (RelayEstablished) return true;
            if (!Power.TryStart(1, PowerActivity.Relay | PowerActivity.Listening, out reason)) return false;
            RelayEstablished = Listening = Started = true;
            Forwarding = true;
            Log("Two authenticated tunnel legs established through CODEBREAKER. Inner cipher messages are copied and forwarded.");
            return true;
        }

        public bool SetForwarding(bool enabled)
        {
            if (!Powered || !RelayEstablished || Outcome != MissionOutcome.Active) return false;
            Forwarding = enabled;
            if (enabled) FlushRelay();
            Log(enabled ? "Relay forwarding. Held messages delivered." : "Relay holding traffic. Recipients cannot receive held messages.");
            return true;
        }

        private void FlushRelay()
        {
            foreach (var packet in heldPackets)
            { packet.Forwarded = true; Delivered.Add(packet); }
            heldPackets.Clear();
        }

        public void DisconnectCable()
        {
            FlushRelay();
            CableConnected = false;
            Listening = false;
            RelayEstablished = false;
            Power.Stop(1, PowerActivity.Relay | PowerActivity.Listening);
            Log("Proxy disconnected. Direct delivery restored; passive receiver unchanged.");
        }

        public bool SetListening(bool enabled) => SetListening(enabled, out _);
        public bool SetListening(bool enabled, out string reason)
        {
            reason = "Insert your relay with mitm first.";
            if (enabled && (!Powered || !CableConnected || !RelayEstablished || Outcome != MissionOutcome.Active)) return false;
            if (enabled && !Power.TryStart(1, PowerActivity.Listening, out reason)) return false;
            if (!enabled) Power.Stop(1, PowerActivity.Listening);
            reason = "";
            Listening = enabled;
            Changed?.Invoke();
            return true;
        }

        public void Tune(RadioChannel channel)
        {
            if (channel != TunedChannel)
            {
                FlushRelay();
                RelayEstablished = Listening = false;
                Power.Stop(1, PowerActivity.Relay | PowerActivity.Listening);
            }
            TunedChannel = channel;
            Log("Proxy tuned to " + ChannelName(channel) + ".");
        }

        public void Advance(float seconds)
        {
            if (!Started || Paused || Outcome != MissionOutcome.Active || seconds <= 0 ||
                float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            // Resolve boundaries chronologically so a long frame cannot skip an order or loss.
            while (seconds > 0 && Outcome == MissionOutcome.Active)
            {
                float slice = Math.Min(seconds, SessionEndsAt - Elapsed);
                Elapsed += slice;
                seconds -= slice;
                EmitDueOrders();
                if (Elapsed >= SessionEndsAt) ResolveSession(SessionEndReason.DeadlineExpired);
                else break;
            }
            Changed?.Invoke();
        }

        private void EmitDueOrders()
        {
            while (true)
            {
                ScheduledOrder next = null;
                foreach (var candidate in orders)
                    if (candidate.Next < SessionEndsAt && candidate.Next <= Elapsed && (next == null || candidate.Next < next.Next))
                        next = candidate;
                if (next == null) break;
                var packet = new Transmission
                {
                    Id = nextId++, SessionNumber = SessionNumber, SentAt = next.Next, Channel = next.Channel,
                    Sender = next.Sender, Recipient = next.Recipient, Ciphertext = Encrypt(next.Plaintext),
                    Cipher=cipher, Evidence=puzzle.Evidence, KnownText=puzzle.KnownText, KnownCipher=puzzle.KnownCipher
                };
                bool relay = Powered && CableConnected && RelayEstablished && TunedChannel == next.Channel;
                bool passive = ReceiverPowered && ReceiverConnected && ReceiverListening &&
                    (ReceiverAddress == null ? ReceiverChannel == next.Channel :
                    packet.SenderAddress == ReceiverAddress || packet.RecipientAddress == ReceiverAddress);
                if (passive)
                {
                    captureHistory.Add(new CapturedFrame(packet, true));
                    var observation = new TunnelObservation { Id = packet.Id, SessionNumber = SessionNumber, SentAt = packet.SentAt,
                        Sender = packet.Sender, Recipient = packet.Recipient, Channel = packet.Channel };
                    TunnelCaptures.Add(observation);
                    TunnelObserved?.Invoke(observation);
                }
                packet.RelayRecorded = relay && Listening;
                packet.Forwarded = !relay || Forwarding;
                if (!packet.Forwarded) heldPackets.Add(packet);
                if (packet.RelayRecorded)
                {
                    captureHistory.Add(new CapturedFrame(packet, false));
                    packet.Intercepted = true;
                    Captured.Add(packet);
                    RegisterOracle(packet);
                    PacketCaptured?.Invoke(packet);
                }
                else MissedPackets++;
                if (packet.Forwarded) Delivered.Add(packet);
                if (next.Ambient) ScheduleAmbient(next, next.Next);
                else next.Next = next.Repeat > 0 ? next.Next + (randomTraffic ? trafficRandom.Next(10, 41) : next.Repeat) : float.PositiveInfinity;
            }
        }

        public ReportAssessment Submit(IntelligenceReport report)
        {
            var assessment = AssessReport(report);
            if (!assessment.Accepted)
            {
                if (Started && Outcome == MissionOutcome.Active)
                {
                    ResolveSession(SessionEndReason.FalseReport, reportError: assessment.Message);
                    return new ReportAssessment { Accepted = false, Message = CommanderMessage };
                }
                return Reject(assessment.Message);
            }
            string destination = Sites.First(s => Normalize(s.Name) == Normalize(report.Target)).Name;
            ResolveSession(SessionEndReason.ReportAccepted, destination);
            return new ReportAssessment { Accepted = true, Message = CommanderMessage };
        }

        public ReportAssessment AssessReport(IntelligenceReport report)
        {
            ReportAssessment Missing(string message) => new ReportAssessment { Accepted = false, Message = message };
            if (Outcome != MissionOutcome.Active)
                return Missing("This operation is closed. Start a new shift to try again.");
            if (report == null || string.IsNullOrWhiteSpace(report.Plaintext))
                return Missing("No transcription attached. Write the complete decrypted order on this sheet, or use a saved Python reading. Selecting Attack alone does not attach the order.");
            if (!Captured.Any(IsCurrentOrder))
                return Missing("Capture a command order from the current session before filing a report. Archived orders cannot resolve a new session.");
            if (!VerifyOrderReading(report.Plaintext).Correct)
                return Missing("The attached transcription does not match the current command order. Include the complete message, not just its action or destination. Recheck your pencil reading or script variables.");
            if (Normalize(report.EnemyAction) != Normalize(sessionAction))
                return Missing("Choose the enemy action written in your transcription: Attack or Defend.");
            if (Regex.Replace(report.Time ?? "", @"[^0-9]", "") != SessionTime)
                return Missing("Choose the four-digit execution time written in your transcription.");
            if (sessionAction == "Attack" && Normalize(report.Target) != Normalize(attackTarget.Name))
                return Missing("Choose the city named in the attack order. This sends our reinforcement to that city.");
            if (sessionAction == "Defend" && !Sites.Any(s => Normalize(s.Name) == Normalize(report.Target) &&
                s.HomeOwner == Allegiance.Enemy && s.Owner == Allegiance.Enemy && !defendedCities.Contains(s.Name)))
                return Missing("Choose an enemy stronghold that is still occupied and is NOT defended in this order.");
            if (string.IsNullOrWhiteSpace(report.Recommendation))
                return Missing("Attach a reserve instruction to the dispatch.");
            return new ReportAssessment { Accepted = true, Message = "Ready to stamp. The transcription and dispatch agree." };
        }

        private void StopNetworkPower()
        {
            FlushRelay();
            Listening = ReceiverListening = RelayEstablished = false;
            Forwarding = true;
            Power.Stop(0, PowerActivity.Listening);
            Power.Stop(1, PowerActivity.Listening | PowerActivity.Relay);
        }

        private ReportAssessment Reject(string message)
        {
            CommanderMessage = message;
            Log("Dispatch unavailable. " + message);
            return new ReportAssessment { Accepted = false, Message = message };
        }

        private void Log(string message)
        {
            Journal.Add(Clock + "  " + message);
            Changed?.Invoke();
        }

        private static string Normalize(string value) =>
            Regex.Replace((value ?? "").ToUpperInvariant(), @"[^A-Z0-9]+", " ").Trim();

        public string Clock => TimeSpan.FromSeconds(5 * 3600 + 52 * 60 + Elapsed).ToString(@"hh\:mm\:ss");
        public string Remaining => TimeSpan.FromSeconds(Math.Ceiling(Math.Max(0, SessionEndsAt - Elapsed))).ToString(@"mm\:ss");
        public static string ChannelName(RadioChannel channel) =>
            "CIRCUIT / " + NetworkMap.Route(channel);
    }
}
