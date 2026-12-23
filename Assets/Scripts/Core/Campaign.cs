using System;
using System.Collections.Generic;
using System.Linq;

namespace Codebreaker
{
    public enum SessionEndReason { ReportAccepted, DeadlineExpired, FalseReport }

    public sealed class SessionResult
    {
        public int Number;
        public bool ReportAccepted;
        public SessionEndReason Reason;
        public string Action, City, Message, Order, ExecutionTime;
        public int FriendlyCities, CapturedStrongholds;
        public string Status => ReportAccepted ? "SUCCESS / REPORT ACCEPTED" :
            Reason == SessionEndReason.FalseReport ? "FAILED / FALSE REPORT" : "FAILED / TIME EXPIRED";
        public string ReportText => "SESSION " + Number + " / " + Status + "\n\n" + Message +
            "\n\nENEMY ORDER\n" + Order + "\n\nCITIES HELD " + FriendlyCities + "/12" +
            " / STRONGHOLDS CAPTURED " + CapturedStrongholds + "/4\n";
    }

    public sealed partial class MissionSimulation
    {
        public const int FriendlyCityCount = 12, EnemyCityCount = 4;
        public float SessionDuration { get; private set; }
        public int SessionNumber { get; private set; }
        public float SessionStartedAt { get; private set; }
        public float SessionEndsAt => SessionStartedAt + SessionDuration;
        public string SessionTime => TimeSpan.FromSeconds(5 * 3600 + 52 * 60 + SessionEndsAt).ToString(@"hhmm");
        public int FriendlyCities => Sites.Count(s => s.HomeOwner == Allegiance.Allied && s.Owner == Allegiance.Allied);
        public int CapturedStrongholds => Sites.Count(s => s.HomeOwner == Allegiance.Enemy && s.Owner == Allegiance.Allied);
        public string CampaignStatus => "SESSION " + SessionNumber + " / " + Remaining + " LEFT   |   CITIES " +
            FriendlyCities + "/12   |   STRONGHOLDS " + CapturedStrongholds + "/4";
        public List<SessionResult> SessionHistory { get; } = new List<SessionResult>();
        private readonly Random campaignRandom;
        private readonly bool randomOpening;
        private readonly bool randomSessions;
        private readonly float baseSessionDuration;
        private string sessionAction, sessionOrder;
        private BattlefieldSite attackTarget;
        private readonly HashSet<string> defendedCities = new HashSet<string>();

        private static List<BattlefieldSite> CreateCampaignSites()
        {
            var sites = new List<BattlefieldSite>
            {
                new BattlefieldSite("Westhaven HQ", "ALLIED HQ", Allegiance.Allied, "Reserve command"),
                new BattlefieldSite("Alder Bridge", "CROSSING", Allegiance.Allied, "Friendly garrison"),
                new BattlefieldSite("East Ridge", "WOLF", Allegiance.Enemy, "Enemy stronghold"),
                new BattlefieldSite("North Depot", "SUPPLY", Allegiance.Enemy, "Enemy stronghold"),
                new BattlefieldSite("Falcon Command Post", "FALCON", Allegiance.Enemy, "Enemy stronghold"),
                new BattlefieldSite("Ironport", "HARBOR", Allegiance.Enemy, "Enemy stronghold")
            };
            foreach (string name in new[] { "Oakfield", "Rivergate", "Stoneford", "Ashbury", "Pinecrest",
                "Millhaven", "Greywick", "Southbank", "Elmstead", "Kingscross" })
                sites.Add(new BattlefieldSite(name, "GARRISON", Allegiance.Allied, "Friendly garrison"));
            return sites;
        }

        private void BeginSession()
        {
            SessionNumber++;
            cipher=rotateCiphers?CipherCatalogue.All[(Array.FindIndex(CipherCatalogue.All,d=>d.Kind==initialCipher)+SessionNumber-1)%CipherCatalogue.All.Length].Kind:initialCipher;
            puzzle=new CipherPuzzle(cipher,unchecked(cipherSeed+SessionNumber*7919),Shift,keyword,columnOrder,rotateCiphers);
            SessionStartedAt = Elapsed;
            // Pick the complete schedule once. Repeated broadcasts, relay holds,
            // and report previews must never reroll either bot's instructions.
            SessionDuration = randomSessions ? baseSessionDuration * (rotateCiphers ? (6+2*(int)CipherCatalogue.Get(cipher).Difficulty)/8f : campaignRandom.Next(6, 11)/8f) : baseSessionDuration;
            orders.Clear();
            defendedCities.Clear();
            ChooseSessionRoute();
            sessionAction = (randomSessions ? campaignRandom.Next(2) == 0 : SessionNumber % 2 == 1) ? "Attack" : "Defend";
            string reply, positions = "", approach = "";
            if (sessionAction == "Attack")
            {
                var friendly = Sites.Where(s => s.HomeOwner == Allegiance.Allied && s.Owner == Allegiance.Allied).ToList();
                // Targets are randomly chosen before broadcasting, so the lost city
                // is both random and the city actually named in the intercepted order.
                attackTarget = SessionNumber == 1 && !randomOpening && !randomSessions ? Sites[1] : friendly[campaignRandom.Next(friendly.Count)];
                var enemy = Sites.Where(s=>s.HomeOwner==Allegiance.Enemy && s.Owner==Allegiance.Enemy).ToList();
                approach = enemy[randomSessions ? campaignRandom.Next(enemy.Count) : 0].Name;
                bool openingExercise = SessionNumber == 1 && !randomSessions && attackTarget.Name == TargetName;
                sessionOrder = openingExercise ? OrderText.Replace("0600", SessionTime) :
                    "FALCON TO WOLF. ATTACK " + attackTarget.Name.ToUpperInvariant() + " AT " + SessionTime +
                    ". ADVANCE FROM " + approach.ToUpperInvariant() + ". CAPTURE THE CITY.";
                reply = openingExercise ? ReplyText.Replace("0600", SessionTime) :
                    "WOLF TO FALCON. ORDER CONFIRMED. ATTACK " + attackTarget.Name.ToUpperInvariant() + " AT " + SessionTime +
                    ". ADVANCE FROM " + approach.ToUpperInvariant() + ". TWO PLATOONS READY. AWAITING EXECUTION TIME.";
            }
            else
            {
                var enemy = Sites.Where(s => s.HomeOwner == Allegiance.Enemy && s.Owner == Allegiance.Enemy).ToList();
                // Leave at least one possible capture, including the last stronghold.
                int count = enemy.Count > 1 ? campaignRandom.Next(1, Math.Min(2, enemy.Count - 1) + 1) : 0;
                for (int i = 0; i < count; i++)
                {
                    int chosen = campaignRandom.Next(enemy.Count);
                    defendedCities.Add(enemy[chosen].Name); enemy.RemoveAt(chosen);
                }
                positions = count == 0 ? "NO CITIES" :
                    string.Join(" AND ", defendedCities.OrderBy(s => s).Select(s => s.ToUpperInvariant()));
                sessionOrder = "FALCON TO WOLF. DEFEND " + positions +
                    " AT " + SessionTime + ". LEAVE OTHER POSITIONS UNGUARDED. HOLD DEFENSIVE POSITIONS.";
                reply = "WOLF TO FALCON. ORDER CONFIRMED. DEFEND " + positions + " AT " + SessionTime +
                    ". OTHER POSITIONS UNGUARDED. AWAITING EXECUTION TIME.";
            }
            if (randomSessions)
            {
                VarySessionMessages(positions, approach, out reply);
                QueueSessionTraffic(reply);
            }
            else
            {
                QueueOrder(Elapsed + 2, RadioChannel.Command, "FALCON / HIGH COMMAND", "WOLF / FIELD UNIT", sessionOrder, 45);
                QueueOrder(Elapsed + 12, RadioChannel.Command, "WOLF / FIELD UNIT", "FALCON / HIGH COMMAND",
                    reply, 45);
                QueueOrder(Elapsed + 6, RadioChannel.Logistics, "SUPPLY / NORTH DEPOT", "WOLF / FIELD UNIT",
                    "SUPPLY TO WOLF. FUEL CONVOY ARRIVES NORTH DEPOT AT 0630. KEEP THE ROAD OPEN.", 35);
                QueueOrder(Elapsed + 100, RadioChannel.Command, "FALCON / HIGH COMMAND", "WOLF / FIELD UNIT",
                    "FALCON TO WOLF. MAINTAIN RADIO DISCIPLINE. RETAIN CURRENT CIPHER SETTINGS. CONFIRM THE CROSSING.", 90);
            }
            QueueAmbientTraffic();
            Log("Session " + SessionNumber + " opened. Decrypt a fresh command order before " + SessionTime + ". " + CampaignStatus);
        }

        private void ResolveSession(SessionEndReason reason, string capture = null, string reportError = null)
        {
            bool accepted = reason == SessionEndReason.ReportAccepted;
            string failure = reason == SessionEndReason.FalseReport ? "False report dispatched." : "Session timer expired.";
            string city = "", message;
            if (sessionAction == "Attack")
            {
                city = attackTarget.Name;
                if (accepted)
                {
                    attackTarget.Activity = "Attack decoded; garrison reinforced. City held.";
                    message = city + " holds. The decoded attack was repelled.";
                }
                else
                {
                    attackTarget.Owner = Allegiance.Enemy;
                    attackTarget.Activity = "Session " + SessionNumber + ": " + failure + " Enemy attack succeeded.";
                    message = failure + " Enemy executed the scheduled attack and captured " + city + ".";
                }
            }
            else if (accepted)
            {
                city = capture;
                var site = Sites.First(s => s.Name == city);
                site.Owner = Allegiance.Allied; site.Activity = "Undefended stronghold captured using decoded defense order.";
                message = "Defense order decoded. We captured undefended " + city + ".";
            }
            else message = failure + " Enemy executed the scheduled defense; the opportunity to capture a stronghold was missed.";

            if (reason == SessionEndReason.FalseReport) message += " " + reportError;
            // A dispatched report commits this session, including a false report.
            // Both bots' scheduled action is resolved at the original execution time.
            Elapsed = SessionEndsAt;
            SessionHistory.Add(new SessionResult { Number = SessionNumber, Action = sessionAction, City = city,
                ReportAccepted = accepted, Reason = reason, Message = message, Order = sessionOrder, ExecutionTime = SessionTime,
                FriendlyCities = FriendlyCities, CapturedStrongholds = CapturedStrongholds });
            CommanderMessage = message;
            Log(message);
            // Pending orders belong to the old round and must not be replayed next round.
            FlushRelay();
            if (CapturedStrongholds == EnemyCityCount || FriendlyCities == 0)
            {
                Outcome = CapturedStrongholds == EnemyCityCount ? MissionOutcome.Success : MissionOutcome.Failure;
                ResultTitle = Outcome == MissionOutcome.Success ? "All four strongholds captured." : "All twelve cities lost.";
                CommanderMessage += " " + ResultTitle;
                StopNetworkPower(); Log(ResultTitle);
            }
            else BeginSession();
        }
    }
}
