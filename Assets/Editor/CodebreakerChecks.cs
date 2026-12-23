using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Codebreaker.Editor
{
    public static class CodebreakerChecks
    {
        private static int checks;
        public static void Run()
        {
            checks = 0;
            CodebreakerCipherChecks.Run();
            Assert(CaesarCipher.Transform("Abc XYZ! 1944", 3) == "Def ABC! 1944", "Caesar preserves case, punctuation and digits");
            Assert(CaesarCipher.Transform(CaesarCipher.Transform("Station 04: Ready.", 101), -101) == "Station 04: Ready.", "Caesar round trip with large and negative shifts");
            Assert(VigenereCipher.Transform("ATTACKATDAWN", "LEMON") == "LXFOPVEFRNHR", "Vigenere known vector");
            Assert(VigenereCipher.Transform("LXFOPVEFRNHR", "LEMON", true) == "ATTACKATDAWN", "Vigenere decryption");
            bool invalid = false;
            try { VigenereCipher.Transform("A", "1"); } catch (ArgumentException) { invalid = true; }
            Assert(invalid, "Invalid cipher key rejected");
            var m = new MissionSimulation();
            Assert(!m.ConnectCable(), "No capture route without powered computer");
            m.Advance(60);
            Assert(m.Elapsed == 0 && m.Captured.Count == 0, "Setup does not consume operation time");
            Assert(m.PlaceComputer() && !m.PlaceComputer(), "One computer slot only");
            m.ConnectCable();
            m.Advance(3);
            Assert(!m.Started && m.Captured.Count == 0, "Connection alone never intercepts traffic");
            TrustEndpoints(m);
            m.EstablishRelay();
            m.Advance(3);
            Assert(m.Captured.Count == 1 && CaesarCipher.Transform(m.Captured[0].Ciphertext, -7) == MissionSimulation.OrderText, "Command order actually encrypted and captured");
            m.Tune(RadioChannel.Logistics);
            Assert(!m.Listening && !m.RelayEstablished, "Changing channel removes relay");
            TrustEndpoints(m);
            m.EstablishRelay();
            m.Advance(10);
            Assert(m.Captured.Count == 2 && m.Captured[1].Channel == RadioChannel.Logistics && m.MissedPackets == 1, "Tuning gates live traffic and misses reply");
            m.DisconnectCable();
            m.Advance(40);
            Assert(m.Captured.Count == 2, "Disconnected terminal cannot capture");
            m.Tune(RadioChannel.Command);
            m.ConnectCable();
            TrustEndpoints(m);
            m.EstablishRelay();
            m.Advance(50);
            Assert(m.Captured.Count > 2, "Repeated broadcasts recover missed orders");
            m.TogglePower();
            int count = m.Captured.Count;
            m.Advance(60);
            Assert(m.Captured.Count == count && !m.Listening, "Power loss stops capture");
            m.TogglePower();
            Assert(!m.Listening && !m.SetListening(true) && m.EstablishRelay(), "Power restoration requires explicit relay insertion");
            m.Paused = true;
            float elapsed = m.Elapsed;
            m.Advance(999);
            Assert(m.Elapsed == elapsed && m.Outcome == MissionOutcome.Active, "Pause freezes mission deadline");
            m.Paused = false;
            var wrong = ValidReport();
            wrong.Plaintext = "DO NOT ATTACK ALDER BRIDGE AT 0600 FROM EAST RIDGE.";
            Assert(!m.AssessReport(wrong).Accepted && m.Outcome == MissionOutcome.Active, "Keyword guesses and contradictory evidence rejected");
            wrong = ValidReport();
            wrong.Time = "0630";
            Assert(!m.AssessReport(wrong).Accepted && m.Outcome == MissionOutcome.Active, "Preflight allows correcting an interpretation before dispatch");
            Assert(m.Submit(ValidReport()).Accepted && m.Outcome == MissionOutcome.Active &&
                m.SessionNumber == 2 && m.FriendlyCities == 12 && m.Sites[1].Owner == Allegiance.Allied && m.Listening,
                "Correct attack report protects its city and opens another timed session with reception intact");
            Assert(!m.AssessReport(ValidReport()).Accepted && m.SessionNumber == 2,"An old report cannot resolve the new session");
            var late = ReadyMission();
            late.Advance(MissionSimulation.Deadline-3);
            Assert(late.Outcome == MissionOutcome.Active && late.SessionNumber == 2 && late.FriendlyCities == 11 &&
                late.Sites[1].Owner == Allegiance.Enemy,"An unanswered attack loses the named city and starts the next session");
            Assert(!late.AssessReport(ValidReport()).Accepted,"Late evidence cannot reverse a resolved attack");
            var noCapture = new MissionSimulation();
            Assert(!noCapture.AssessReport(ValidReport()).Accepted, "Reports require captured command evidence");
            var fast = ReadyMission();
            var slow = ReadyMission();
            fast.Advance(120);
            for (int i = 0; i < 120; i++) slow.Advance(1);
            Assert(fast.Captured.Select(p => p.Id + ":" + p.SentAt + ":" + p.Ciphertext)
                .SequenceEqual(slow.Captured.Select(p => p.Id + ":" + p.SentAt + ":" + p.Ciphertext)),
                "Packet IDs and transmission order are independent of frame rate");
            CheckCampaign();
            CheckSessionCommitment();
            CheckRandomizedTraffic();
            CheckDecryptionVerification();
            CheckPaperDeskWorkflow();
            CheckCipherBench();
            CheckAddressing();
            CheckLiveTraffic();
            CheckTunnelAuthentication();
            CheckStationCommands();
            CheckIndependentComputers();
            CheckEquipmentLayout();
            CheckCipherNotebook();
            CheckPaperWorkbench();
            CheckComputerDesktop();
            CheckPowerBudget();
            CheckFoley();
            Task.Run(CheckRuntime).GetAwaiter().GetResult();
            Debug.Log("CODEBREAKER_CHECKS_OK: " + checks + " checks passed.");
        }

        private static void CheckCipherBench()
        {
            Assert(CipherBenchTools.All.Select(t=>t.Id).Distinct().Count()==CipherBenchTools.All.Length &&
                CipherBenchTools.All.Length==CipherCatalogue.All.Length,"The bench contains one reusable instrument per method");
            var state=new CipherBenchState();
            state.Rotate(-7);
            Assert(state.TrialShift==7,"The displayed Python shift matches the player's strip rotation");
            Assert(state.TryMapping(CaesarCipher.Transform("ATTACK AT 0600.",7),out var reading,out _) && reading=="ATTACK AT 0600.",
                "Alphabet strips apply the player's explicit alignment and preserve digits");
            state.alphabet=new string(CipherBenchState.Alphabet.Reverse().ToArray());
            Assert(!state.TrialShift.HasValue,"An arbitrary substitution cannot be presented as a Caesar shift");
            Assert(state.TryMapping("ZGGZXP 0600",out reading,out _) && reading=="ATTACK 0600",
                "The same alphabet instrument handles an arbitrary substitution rather than only Caesar");
            state.alphabet=new string('A',26);
            Assert(!state.TryMapping("ABC",out _,out _),"Contradictory alphabet mappings require correction");
            state.alphabet=new string('_',26);
            Assert(!state.TrialShift.HasValue,"An unfinished alphabet cannot suggest a shift value");
            Assert(state.TryMapping("ABC 123!",out reading,out _) && reading=="___ 123!","An unfinished pencil alphabet keeps unknowns explicit");
            state.period=2;state.column=0;
            Assert(state.ColumnSample("AB 12CD EF")=="ACE","Period samples count letters without advancing on digits or spaces");
            state.column=1;
            Assert(state.ColumnSample("AB 12CD EF")=="BDF","The selected periodic column changes independently of the mission cipher");
            state.SetWidth(4);state.order="3 1 4 2";
            string message="DEFEND EAST RIDGE AT 0608";
            Assert(state.TryColumns(ColumnarCipher.Transform(message,new[]{2,0,3,1}),out reading,out _) && reading==CipherText.Alphanumeric(message),
                "Column strips reconstruct a trial arrangement with digits and an uneven last row");
            Assert(state.Swap(0,2) && state.order=="1 3 4 2" && !state.Swap(-1,0),"Physical column swaps keep a complete valid permutation");
            state.order="1 1 2 4";
            Assert(!state.TryColumns("ABC123",out _,out _),"Repeated or missing columns cannot silently produce a trial reading");
            state.SetWidth(99);Assert(state.width==12 && PaperAttempt.TryOrder(state.order,12,out _),"Changing the board width resets a valid bounded arrangement");
            var sheet=new PaperWorksheet{bench=state};sheet.bench.tool="periods";sheet.bench.period=7;
            var restored=JsonUtility.FromJson<PaperWorksheet>(JsonUtility.ToJson(sheet));
            Assert(restored.bench.tool=="periods" && restored.bench.period==7 && restored.bench.width==12,
                "Each intercept persists instrument choice, period and column-board settings");
            var kit=UnityEngine.Object.FindFirstObjectByType<ModeledOffice>().Find(OfficeAction.Cipher);
            Assert(kit.transform.Find("Reusable analysis instruments")!=null && kit.label.Contains("ANALYSIS KIT"),
                "The saved room contains the reusable instrument kit with a matching interaction label");
            Assert(kit.transform.Cast<Transform>().Where(t=>t.name=="Alphabet ring").All(t=>!t.gameObject.activeSelf),
                "The old single-purpose drum is retained inactive in the model");
        }

        private static void CheckPaperDeskWorkflow()
        {
            var mission=ReadyMission();var report=ValidReport();report.Plaintext="";
            int journal=mission.Journal.Count;
            Assert(!mission.AssessReport(report).Accepted && mission.AssessReport(report).Message.Contains("No transcription"),
                "Selecting Attack without an attached reading explains the missing transcription");
            Assert(mission.Journal.Count==journal && mission.SessionNumber==1,"Dispatch preflight cannot mutate the campaign");
            report.Plaintext="ATTACK ALDER BRIDGE";
            Assert(!mission.AssessReport(report).Accepted,"A short action alone cannot replace the captured order");
            report.Plaintext=MissionSimulation.OrderText.ToLowerInvariant();report.Target="  alder bridge  ";report.EnemyAction="attack";report.Time="06:00";
            Assert(mission.AssessReport(report).Accepted && mission.Submit(report).Accepted && mission.FriendlyCities==12,
                "A complete manually transcribed attack accepts ordinary case, spacing and clock punctuation");
            var run=new ScriptRun();run.Advance(29.9f);
            Assert(!run.Complete && run.Remaining>0,"Python output waits for all thirty seconds of computer time");
            run.Advance(float.NaN);run.Advance(float.PositiveInfinity);run.Advance(-1);
            Assert(!run.Complete,"Invalid frame deltas cannot finish a Python run");
            run.Advance(.2f);Assert(run.Complete && run.Remaining==0 && run.Progress==1,"Python run completes at the exact time boundary");
            var drawing=new PaperDrawing();drawing.BeginEdit(true);drawing.Point(.1f,.5f);drawing.Point(.9f,.5f);
            var copy=drawing.Copy();drawing.BeginEdit(false);drawing.Erase(.5f,.5f,.05f);
            Assert(drawing.strokes.Count==0 && copy.strokes.Count==1,"The eraser hits stroke segments, with independent copied drafts");
            drawing.Undo();Assert(drawing.strokes.Count==1,"Undo restores an erased pencil stroke");
            drawing.Undo();Assert(drawing.strokes.Count==0,"Undo removes the preceding complete pencil stroke");
            var draft=new PaperAttempt { transcription=MissionSimulation.OrderText,drawing=copy };
            var next=draft.Copy();next.drawing.strokes.Clear();
            Assert(draft.drawing.strokes.Count==1 && next.Reading("ABC")==MissionSimulation.OrderText,"A copied worksheet keeps its transcription and independent marks");
            var restored=JsonUtility.FromJson<PaperAttempt>(JsonUtility.ToJson(draft));
            Assert(restored.drawing.strokes.Count==1 && restored.transcription==draft.transcription,"Paper marks and manual transcriptions persist together");
        }

        private static void CheckDecryptionVerification()
        {
            var empty=new MissionSimulation();
            Assert(empty.VerifyOrderReading(MissionSimulation.OrderText).Verdict==ReadingVerdict.Missing,
                "Knowing an answer without a captured order cannot verify a mission");
            foreach(OperationCipher cipher in Enum.GetValues(typeof(OperationCipher)))
            {
                var mission=new MissionSimulation(9,cipher,"LEMON",new[]{2,0,3,1});
                mission.PlaceComputer();mission.ConnectCable();TrustEndpoints(mission);mission.EstablishRelay();mission.Advance(3);
                var packet=mission.Captured[0];
                string reading=cipher==OperationCipher.Transposition?CipherText.Alphanumeric(MissionSimulation.OrderText):MissionSimulation.OrderText;
                Assert(mission.VerifyDecryption(packet.Id,"A__").Verdict==ReadingVerdict.Incomplete,
                    "Incomplete readings are identified without resolving the mission: "+cipher);
                Assert(mission.VerifyDecryption(packet.Id,"DO NOT "+reading).Verdict==ReadingVerdict.Incorrect,
                    "Wrong readings are explicitly rejected without suggesting a key: "+cipher);
                Assert(mission.VerifyDecryption(packet.Id,reading).Correct && mission.VerifyOrderReading(reading).IsOrder &&
                    mission.SessionNumber==1 && mission.SessionHistory.Count==0,
                    "Verification confirms only the supplied complete reading and leaves dispatch to the player: "+cipher);
                var report=ValidReport();report.Plaintext=reading;
                Assert(mission.Submit(report).Accepted && mission.SessionNumber==2 && mission.Elapsed==MissionSimulation.Deadline &&
                    mission.SessionTime=="0608" && mission.Remaining=="08:00",
                    "Accepted dispatch advances the mission's clock and opens distinct new orders: "+cipher);
                Assert(mission.VerifyDecryption(packet.Id,reading).Verdict==ReadingVerdict.Archived &&
                    mission.VerifyOrderReading(reading).Verdict==ReadingVerdict.Missing,
                    "The previous mission's verified reading cannot look verified for the new mission: "+cipher);
            }
            var supporting=ReadyMission();
            Assert(supporting.VerifyOrderReading("KEY 07: "+MissionSimulation.OrderText).Correct,
                "Verification and dispatch accept the same legacy key-prefix transcription");
            supporting.Advance(10);
            var reply=supporting.Captured.First(p=>p.Sender.StartsWith("WOLF"));
            var verified=supporting.VerifyDecryption(reply.Id,MissionSimulation.ReplyText);
            Assert(supporting.VerifyCapturedReading(MissionSimulation.ReplyText).Correct &&
                !supporting.VerifyCapturedReading(MissionSimulation.ReplyText).IsOrder,
                "Script output verification recognizes a correct reply without misclassifying it as a mission order");
            Assert(verified.Correct && !verified.IsOrder && verified.Message.Contains("supporting traffic"),
                "Correct supporting traffic is distinguished from the command order needed for mission completion");
            Assert(supporting.VerifyDecryption(99999,MissionSimulation.OrderText).Verdict==ReadingVerdict.Missing,
                "A forged packet identity cannot be verified");
        }

        private static void CheckCampaign()
        {
            var openings=new System.Collections.Generic.HashSet<string>();
            for(int seed=0;seed<8;seed++)
            {
                var randomized=new MissionSimulation(randomSeed:seed,randomOpening:true);
                randomized.PlaceComputer();randomized.ConnectCable();TrustEndpoints(randomized);randomized.EstablishRelay();randomized.Advance(3);
                var opening=CurrentReport(randomized);openings.Add(opening.Target);
                Assert(randomized.Sites.Any(s=>s.Name==opening.Target && s.HomeOwner==Allegiance.Allied) && randomized.Submit(opening).Accepted && randomized.FriendlyCities==12,
                    "Random opening target is broadcast, decryptable and defendable for seed "+seed);
            }
            Assert(openings.Count>1,"Normal play randomizes the first attack as well as subsequent attacks");
            var mission=ReadyMission();
            Assert(mission.Sites.Count==16 && mission.FriendlyCities==12 && mission.CapturedStrongholds==0 &&
                mission.Sites.Count(s=>s.HomeOwner==Allegiance.Enemy)==4,"Campaign starts with twelve cities and four enemy strongholds");
            var report=CurrentReport(mission);
            Assert(mission.Submit(report).Accepted && mission.SessionNumber==2 && mission.Remaining=="08:00",
                "Accepted reports open a fresh full-length session");
            var firstResult=mission.SessionHistory[0];
            Assert(firstResult.ReportText.Contains("SUCCESS / REPORT ACCEPTED") && firstResult.FriendlyCities==12 &&
                firstResult.CapturedStrongholds==0 && firstResult.ReportText.Contains(report.Plaintext),
                "Session reports include the accepted outcome, revealed order and territory at completion");
            int captures=mission.Captured.Count;mission.Advance(2);
            Assert(mission.Captured.Count==captures+1 && mission.Captured.Last().SessionNumber==2,
                "The existing listener captures a fresh round order without reconnecting");
            report=CurrentReport(mission);
            Assert(report.EnemyAction=="Defend","Enemy alternates attack and defense orders");
            string defended=mission.Sites.First(s=>s.HomeOwner==Allegiance.Enemy &&
                report.Plaintext.Contains(s.Name.ToUpperInvariant())).Name;
            string valid=report.Target;report.Target=defended;
            Assert(!mission.AssessReport(report).Accepted && mission.CapturedStrongholds==0 && mission.SessionNumber==2,
                "Correctly reading a defense order cannot capture a defended stronghold");
            report.Target="Westhaven HQ";
            Assert(!mission.AssessReport(report).Accepted,"A defense report cannot claim a friendly city");
            report.Target=valid;
            Assert(mission.Submit(report).Accepted && mission.CapturedStrongholds==1 && mission.SessionNumber==3,
                "Decoded defense captures exactly one undefended enemy stronghold");
            Assert(firstResult.CapturedStrongholds==0 && mission.SessionHistory.Last().CapturedStrongholds==1,
                "Earlier session reports retain their territory snapshot after later captures");
            Assert(!mission.AssessReport(report).Accepted && mission.CapturedStrongholds==1,"Repeated reports cannot capture another city");
            while(mission.Outcome==MissionOutcome.Active)
            {
                mission.Advance(2);
                var current=CurrentReport(mission);
                if(current.EnemyAction=="Attack")
                    Assert(mission.Sites.Where(s=>s.HomeOwner==Allegiance.Enemy && s.Owner==Allegiance.Allied).All(s=>!current.Plaintext.Contains("ADVANCE FROM "+s.Name.ToUpperInvariant())),
                        "Later attacks stage from a remaining enemy stronghold rather than a captured city");
                Assert(mission.Submit(current).Accepted,"Fresh current-session evidence advances the campaign");
            }
            Assert(mission.Outcome==MissionOutcome.Success && mission.CapturedStrongholds==4 && mission.FriendlyCities==12 &&
                !mission.Listening && mission.Power.Used==1,"Capturing all four strongholds wins and releases network power");
            int history=mission.SessionHistory.Count;mission.Advance(99999);
            Assert(mission.SessionHistory.Count==history&&!mission.Submit(report).Accepted,"Completed campaigns cannot resolve further rounds");

            var timeout=ReadyMission();
            timeout.Advance(MissionSimulation.Deadline-3);
            Assert(timeout.FriendlyCities==11 && timeout.SessionHistory.Count==1 && timeout.SessionNumber==2,
                "Exact deadline applies one enemy attack, with no extra frame needed");
            Assert(timeout.SessionHistory[0].ReportText.Contains("FAILED / TIME EXPIRED") &&
                timeout.SessionHistory[0].FriendlyCities==11 && timeout.SessionHistory[0].CapturedStrongholds==0,
                "A deadline produces a failure report with the city-loss consequence");
            timeout.Advance(MissionSimulation.Deadline);
            Assert(timeout.FriendlyCities==11 && timeout.CapturedStrongholds==0 && timeout.SessionNumber==3,
                "Missing a defense deadline closes its opportunity without inventing an attack");
            timeout.Paused=true;float elapsed=timeout.Elapsed;timeout.Advance(10000);
            Assert(timeout.Elapsed==elapsed && timeout.SessionNumber==3,"Pause freezes session timers and territorial outcomes");
            timeout.Paused=false;timeout.Advance(MissionSimulation.Deadline*24);
            Assert(timeout.Outcome==MissionOutcome.Failure && timeout.FriendlyCities==0 && timeout.SessionHistory.Count==23 &&
                timeout.Sites.Where(s=>s.HomeOwner==Allegiance.Allied).All(s=>s.Owner==Allegiance.Enemy),
                "Unanswered attacks select remaining friendly cities without duplicates and lose only after twelve losses");
            var fast=ReadyMission();var slow=ReadyMission();
            fast.Advance(1500);for(int i=0;i<1500;i++)slow.Advance(1);
            Assert(fast.SessionNumber==slow.SessionNumber && fast.FriendlyCities==slow.FriendlyCities &&
                fast.Captured.Select(p=>p.Id+":"+p.SentAt+":"+p.Ciphertext).SequenceEqual(slow.Captured.Select(p=>p.Id+":"+p.SentAt+":"+p.Ciphertext)),
                "Long updates resolve rounds, random targets and transmissions in chronological order");
            float before=slow.Elapsed;slow.Advance(float.PositiveInfinity);slow.Advance(float.NaN);
            Assert(slow.Elapsed==before,"Non-finite frame times cannot corrupt campaign state");
        }

        private static void CheckSessionCommitment()
        {
            var actions = new System.Collections.Generic.HashSet<string>();
            var durations = new System.Collections.Generic.HashSet<float>();
            var attackCities = new System.Collections.Generic.HashSet<string>();
            var defenseOrders = new System.Collections.Generic.HashSet<string>();
            for (int seed = 0; seed < 24; seed++)
            {
                var mission = new MissionSimulation(randomSeed: seed, randomSessions: true);
                mission.PlaceComputer(); mission.ConnectCable();
                for (int round = 0; round < 3; round++)
                {
                    mission.Tune(mission.SessionChannel); TrustEndpoints(mission); mission.EstablishRelay();
                    mission.Advance(13);
                    var report = CurrentReport(mission);
                    actions.Add(report.EnemyAction); durations.Add(mission.SessionDuration);
                    if (report.EnemyAction == "Attack") attackCities.Add(report.Target);
                    else defenseOrders.Add(report.Plaintext);
                    Assert(mission.SessionDuration >= 360 && mission.SessionDuration <= 600 &&
                        report.Plaintext.Contains(" AT " + mission.SessionTime),
                        "Random session execution time matches its six-to-ten-minute deadline");
                    string instruction = System.Text.RegularExpressions.Regex.Match(report.Plaintext,
                        @"\. ((?:ATTACK|DEFEND) .+? AT \d{4})\.").Groups[1].Value;
                    string reply = CaesarCipher.Transform(mission.Captured.Last(p => p.SessionNumber == mission.SessionNumber &&
                        p.Channel == mission.SessionChannel && p.SenderAddress == mission.SessionRecipient.Address).Ciphertext, -mission.Shift);
                    Assert(instruction.Length > 0 && reply.Contains(instruction),
                        "Both bots commit to the same randomized action, destinations and execution time");
                    int session = mission.SessionNumber, cities = mission.FriendlyCities;
                    float deadline = mission.SessionEndsAt;
                    mission.SetForwarding(false);
                    mission.Advance(deadline - mission.Elapsed - .25f);
                    var broadcasts = mission.Captured.Where(p => p.SessionNumber == session && p.Channel == mission.SessionChannel && p.SenderAddress == mission.SessionSender.Address)
                        .Select(p => CaesarCipher.Transform(p.Ciphertext, -mission.Shift)).ToList();
                    Assert(broadcasts.Count > 1 && broadcasts.Where(p => p.Contains(". ATTACK ") || p.Contains(". DEFEND "))
                        .All(p => p == report.Plaintext) && mission.FriendlyCities == cities && mission.SessionNumber == session,
                        "Repeated broadcasts and held traffic cannot reroll or execute a session early");
                    mission.Advance(.25f);
                    var result = mission.SessionHistory.Last();
                    Assert(result.Reason == SessionEndReason.DeadlineExpired && result.Order == report.Plaintext &&
                        result.ExecutionTime == report.Time && mission.SessionNumber == session + 1 &&
                        mission.FriendlyCities == cities - (report.EnemyAction == "Attack" ? 1 : 0),
                        "The committed bot action executes exactly at its deadline even with traffic held");
                    if (report.EnemyAction == "Attack")
                        Assert(mission.Sites.First(s => s.Name == report.Target).Owner == Allegiance.Enemy,
                            "The randomly ordered destination is the city actually captured");
                }
            }
            Assert(actions.Count == 2 && durations.Count > 1 && attackCities.Count > 1 && defenseOrders.Count > 1,
                "Normal sessions randomize actions, execution times and destinations across seeds");

            foreach (bool defense in new[] { false, true })
            {
                var expired = ReadyMission();
                if (defense) { expired.Submit(CurrentReport(expired)); expired.Advance(2); }
                expired.Advance(expired.SessionEndsAt - expired.Elapsed);
                for (int error = 0; error < 6; error++)
                {
                    var failed = ReadyMission();
                    if (defense) { failed.Submit(CurrentReport(failed)); failed.Advance(2); }
                    var report = CurrentReport(failed);
                    if (error == 0) report.Plaintext = "FALSE ORDER";
                    if (error == 1) report.EnemyAction = defense ? "Attack" : "Defend";
                    if (error == 2) report.Time = "2359";
                    if (error == 3) report.Target = defense ? "Westhaven HQ" : "East Ridge";
                    if (error == 4) report.Recommendation = "";
                    if (error == 5) report = null;
                    int history = failed.SessionHistory.Count, session = failed.SessionNumber;
                    float elapsed = failed.Elapsed;
                    Assert(!failed.AssessReport(report).Accepted && failed.SessionHistory.Count == history && failed.Elapsed == elapsed,
                        "Draft assessment remains safe before stamping, error " + error);
                    var assessment = failed.Submit(report);
                    Assert(!assessment.Accepted && failed.SessionHistory.Count == history + 1 && failed.SessionNumber == session + 1 &&
                        failed.SessionHistory.Last().Reason == SessionEndReason.FalseReport &&
                        failed.SessionHistory.Last().Order == expired.SessionHistory.Last().Order &&
                        failed.Elapsed == expired.Elapsed && failed.Sites.Select(s => s.Owner).SequenceEqual(expired.Sites.Select(s => s.Owner)),
                        "A false stamped report has exactly the timeout consequence for " + (defense ? "defense" : "attack") + ", error " + error);
                }
            }
            var setup = new MissionSimulation();
            Assert(!setup.Submit(null).Accepted && setup.SessionHistory.Count == 0 && setup.SessionNumber == 1,
                "Unavailable dispatch during untimed setup cannot execute a bot action");
        }

        private static void CheckRandomizedTraffic()
        {
            var routes = new System.Collections.Generic.HashSet<string>();
            var headings = new System.Collections.Generic.HashSet<string>();
            for (int seed = 0; seed < 128; seed++)
            {
                var mission = new MissionSimulation(randomSeed: seed, randomSessions: true, randomTraffic: true);
                var sender = mission.SessionSender; var recipient = mission.SessionRecipient;
                var channel = mission.SessionChannel;
                routes.Add(sender.Id + ">" + recipient.Id);
                Assert(sender != recipient && NetworkMap.EnemyHosts.Contains(sender) && NetworkMap.EnemyHosts.Contains(recipient),
                    "Session orders use two distinct enemy hosts, never the allied main port");
                Assert(mission.SessionBriefing.Contains(sender.Address) && !mission.SessionBriefing.Contains(recipient.Address),
                    "Listening lead provides a starting host without disclosing the peer to discover");
                mission.ToggleReceiverPower();
                DeskCommands.TryExecute("net scan", mission, true, out var scan);
                Assert(scan.Contains(mission.SessionBriefing), "Scan includes the current listening lead");
                DeskCommands.TryExecute("net connect " + sender.Address, mission, true, out _);
                DeskCommands.TryExecute("sniff", mission, true, out _);
                mission.Advance(14);
                var observed = mission.TunnelCaptures.First();
                Assert(observed.SenderAddress == sender.Address && observed.RecipientAddress == recipient.Address &&
                    mission.TunnelCaptures.Any(p => p.SenderAddress == recipient.Address && p.RecipientAddress == sender.Address) &&
                    mission.Captured.Count == 0, "Sniff reveals both directions of the session pair without revealing the inner message");
                DeskCommands.TryExecute("sniff stop", mission, true, out _);
                mission.PlaceComputer();
                DeskCommands.TryExecute("net connect " + observed.SenderAddress + " " + observed.RecipientAddress, mission, false, out _);
                DeskCommands.TryExecute("tunnel trust " + observed.SenderAddress, mission, false, out _);
                DeskCommands.TryExecute("tunnel trust " + observed.RecipientAddress, mission, false, out _);
                DeskCommands.TryExecute("mitm " + observed.SenderAddress + " " + observed.RecipientAddress, mission, false, out _);
                mission.Advance(45);
                var order = mission.Captured.First(mission.IsCurrentOrder);
                var report = CurrentReport(mission);
                headings.Add(report.Plaintext.Split('.')[0]);
                Assert(mission.VerifyOrderReading(report.Plaintext).Correct && mission.AssessReport(report).Accepted,
                    "An order discovered on any enemy circuit can be decrypted and reported");
                string originalSender = order.Sender;
                order.Sender = recipient.Id;
                Assert(!mission.IsCurrentOrder(order), "Matching text on the wrong source cannot impersonate the order");
                order.Sender = originalSender;

                var replay = new MissionSimulation(randomSeed: seed, randomSessions: true, randomTraffic: true);
                replay.ToggleReceiverPower(); replay.ConnectReceiver(sender.Address); replay.SetReceiverListening(true);
                for (int second = 0; second < 59; second++) replay.Advance(1);
                Assert(replay.SessionChannel == channel && replay.SessionSender == sender &&
                    replay.Delivered.Select(p => p.SenderAddress + ":" + p.RecipientAddress + ":" + p.SentAt + ":" + p.Ciphertext)
                    .SequenceEqual(mission.Delivered.Select(p => p.SenderAddress + ":" + p.RecipientAddress + ":" + p.SentAt + ":" + p.Ciphertext)),
                    "Seeded conversations and wording are deterministic across frame sizes and capture choices");
                Assert(mission.Submit(report).Accepted && mission.SessionChannel != channel && !mission.RelayEstablished &&
                    mission.VerifyDecryption(order.Id, report.Plaintext).Verdict == ReadingVerdict.Archived,
                    "Next session changes circuit, releases the old relay and rejects the previous reading");
                DeskCommands.TryExecute("briefing", mission, false, out var briefing);
                Assert(briefing == mission.SessionBriefing, "Briefing command follows the new session");
            }
            Assert(routes.Count == 12 && headings.Count > 12,
                "All twelve directed enemy routes and varied message openings are exercised across seeds");
            foreach (var definition in CipherCatalogue.All)
            {
                // Reveal a completed seeded session, then replay it through capture
                // and verification to cover every cipher with varied message text.
                var completed = new MissionSimulation(cipher: definition.Kind, randomSeed: 37, randomSessions: true);
                completed.ToggleReceiverPower(); completed.ConnectReceiver(completed.SessionSender.Address);
                completed.SetReceiverListening(true); completed.Advance(completed.SessionDuration);
                string plain = completed.SessionHistory[0].Order;
                var mission = new MissionSimulation(cipher: definition.Kind, randomSeed: 37, randomSessions: true);
                mission.PlaceComputer(); mission.Tune(mission.SessionChannel); mission.ConnectCable();
                TrustEndpoints(mission); mission.EstablishRelay(); mission.Advance(3);
                Assert(mission.VerifyOrderReading(plain).Correct,
                    "Varied order survives encryption and verification: " + definition.Name);
                bool attack = plain.Contains(". ATTACK ");
                string target = attack ? System.Text.RegularExpressions.Regex.Match(plain, @"ATTACK (.+?) AT \d{4}").Groups[1].Value :
                    mission.Sites.First(s => s.HomeOwner == Allegiance.Enemy && !plain.Contains(s.Name.ToUpperInvariant())).Name;
                var report = new IntelligenceReport { Plaintext = plain, Target = target, EnemyAction = attack ? "Attack" : "Defend",
                    Time = mission.SessionTime, Recommendation = "Act on decoded order" };
                Assert(mission.Submit(report).Accepted, "Varied order resolves a session with " + definition.Name);
            }
        }

        private static IntelligenceReport CurrentReport(MissionSimulation mission)
        {
            var packet=mission.Captured.First(mission.IsCurrentOrder);
            string plain=CaesarCipher.Transform(packet.Ciphertext,-mission.Shift);
            bool attack=plain.Contains(". ATTACK ");
            string target=attack?System.Text.RegularExpressions.Regex.Match(plain,@"ATTACK (.+?) AT \d{4}").Groups[1].Value:
                mission.Sites.First(s=>s.HomeOwner==Allegiance.Enemy && s.Owner==Allegiance.Enemy &&
                    !plain.Contains(s.Name.ToUpperInvariant())).Name;
            if(attack)target=mission.Sites.First(s=>s.Name.ToUpperInvariant()==target).Name;
            return new IntelligenceReport { Plaintext=plain,Target=target,EnemyAction=attack?"Attack":"Defend",
                Time=mission.SessionTime,Recommendation=attack?"Reinforce city":"Capture undefended city" };
        }

        private static void CheckFoley()
        {
            foreach(OfficeSound kind in Enum.GetValues(typeof(OfficeSound)))
            {
                for(int variation=0;variation<3;variation++)
                {
                    var samples=OfficeFoley.Samples(kind,variation);
                    Assert(samples.All(v=>!float.IsNaN(v) && !float.IsInfinity(v) && Math.Abs(v)<.6f) &&
                        samples.Sum(v=>(double)v*v)>.01 && Math.Abs(samples.Average())<.01 &&
                        Math.Abs(samples[0])<.0001 && Math.Abs(samples[samples.Length-1])<.0001,
                        kind+" foley "+variation+" has headroom, audible energy, no DC offset and silent endpoints");
                }
            }
            var air=OfficeFoley.RoomAir();
            var loop=new float[air.samples];air.GetData(loop,0);
            float largestStep=0;
            for(int i=1;i<loop.Length;i++)largestStep=Mathf.Max(largestStep,Mathf.Abs(loop[i]-loop[i-1]));
            Assert(loop.All(v=>Math.Abs(v)<.2f) && Math.Abs(loop[0]-loop[loop.Length-1])<=largestStep,
                "Room air stays quiet and crosses its loop boundary without a click");
            UnityEngine.Object.DestroyImmediate(air);
        }

        private static void CheckCipherNotebook()
        {
            var blank=new CipherEvidence("123 !? é");
            Assert(blank.Letters.Length==0 && blank.Digits==3 && blank.Coincidence==0,
                "Analysis excludes non-ASCII letters, digits and punctuation without NaN");
            Assert(new CipherEvidence("A").Coincidence==0,"One-letter evidence cannot divide by zero");
            var counts=new CipherEvidence("Aa bb!");
            Assert(counts.Counts[0]==2 && counts.Counts[1]==2 && counts.Letters=="AABB" &&
                Math.Abs(counts.Coincidence-1d/3)<.000001,"Letter normalization and unbiased coincidence use actual sample counts");
            var original=new CipherEvidence("ATTACK THE EAST GATE AT DAWN");
            var shifted=new CipherEvidence(CaesarCipher.Transform("ATTACK THE EAST GATE AT DAWN",13));
            Assert(Math.Abs(original.Coincidence-shifted.Coincidence)<.000001 &&
                original.Counts.OrderBy(x=>x).SequenceEqual(shifted.Counts.OrderBy(x=>x)),
                "Coincidence is invariant under monoalphabetic substitution, not an answer detector");
            Assert(new CipherEvidence("ABC-XYZ ABC").RepeatedGroups=="ABC ×2  gap 6",
                "Repeat distances use letters only and report actual positions");
            Assert(Math.Abs(new CipherEvidence("ABABABAB").PeriodCoincidence[2]-1)<.000001,
                "Periodic evidence measures each column independently");
            var notes=new CipherNotebook();
            var entry=notes.Entry(1,"caesar");entry.verdict=CipherVerdict.RuledOut;entry.reason="No consistent reading";
            Assert(notes.Verdict(1,"caesar")==CipherVerdict.RuledOut && notes.Verdict(2,"caesar")==CipherVerdict.Unexamined &&
                notes.Verdict(1,"vigenere")==CipherVerdict.Unexamined,"Eliminations stay with their own intercept and method");
            string json=JsonUtility.ToJson(notes);
            var restored=JsonUtility.FromJson<CipherNotebook>(json);
            Assert(restored.Entry(1,"caesar").reason==entry.reason && restored.Verdict(1,"caesar")==CipherVerdict.RuledOut,
                "Notebook notes and marks survive JSON round trip");
            restored.Entry(1,"caesar").verdict=CipherVerdict.Unexamined;
            Assert(restored.Entry(1,"caesar").reason==entry.reason && new CipherNotebook().entries.Count==0,
                "Reconsideration preserves reasoning and a new operation starts clean");
            Assert(CipherHandbook.Methods.Select(m=>m.Id).Distinct().Count()==CipherHandbook.Methods.Length &&
                CipherHandbook.Methods.All(m=>!string.IsNullOrEmpty(m.Test)&&!string.IsNullOrEmpty(m.Against)&&!string.IsNullOrEmpty(m.Caution)),
                "Each reference has a unique identity, a test, contrary evidence and limitations");
        }

        private static void CheckPaperWorkbench()
        {
            Assert(ColumnarCipher.Transform("ATTACK AT 0600", new[] {2,0,1}) == "TK00AAA6TCT0",
                "Columnar known vector preserves the attack time and removes formatting");
            const string alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            for(int width=2;width<=12;width++)
            {
                var order=Enumerable.Range(0,width).Reverse().ToArray();
                for(int length=0;length<=alphabet.Length;length++)
                {
                    string sample=alphabet.Substring(0,length);
                    Assert(ColumnarCipher.Transform(ColumnarCipher.Transform(sample,order),order,true)==sample,
                        "Columnar round trip with short/uneven rows: "+width+" / "+length);
                }
            }
            bool invalid=false;
            try{ColumnarCipher.Transform("TEST",new[]{0,0});}catch(ArgumentException){invalid=true;}
            Assert(invalid,"Duplicate transposition columns rejected");
            Assert(!PaperAttempt.TryOrder("3 1 1 2",4,out _)&&!PaperAttempt.TryOrder("3 1 x 2",4,out _) &&
                PaperAttempt.TryOrder("3 1 4 2",4,out var parsed)&&parsed.SequenceEqual(new[]{2,0,3,1}),
                "Paper column orders require an exact one-based permutation");
            var pencil=new PaperAttempt();pencil.SetGuess("ABBA!",1,'T');
            Assert(pencil.Reading("ABBA!")=="_T__!","Independent pencil marks leave other positions blank");
            pencil.method=PaperMethod.Substitution;pencil.guesses="";pencil.SetGuess("ABBA!",1,'T');
            Assert(pencil.Reading("ABBA!")=="_TT_!","Substitution guesses follow the symbol across a message");
            pencil.SetGuess("ABBA!",2,'_');
            Assert(pencil.Reading("ABBA!")=="____!","Erasing a substitution guess erases that mapping");
            pencil.method=PaperMethod.Shift;pencil.SetGuess("DWWDFN 0600",0,'A');
            Assert(pencil.Reading("DWWDFN 0600")=="ATTACK 0600","A Caesar pencil guess applies one shift to all letters");
            Assert(pencil.key=="3" && pencil.TrialShift("DWWDFN 0600")==3,
                "A pencil guess synchronizes the paper wheel and Python shift");
            pencil.key="";
            Assert(pencil.TrialShift("DWWDFN 0600")==3,"The wheel restores older pencil-only Caesar drafts");
            pencil.SetGuess("DWWDFN 0600",0,'_');
            Assert(!pencil.TrialShift("DWWDFN 0600").HasValue,"Erasing a Caesar guess clears the trial shift");
            for(int shift=0;shift<26;shift++)
            {
                string ciphertext=CaesarCipher.Transform("ATTACK AT 0600. ZEBRA!",shift);
                pencil.SetShift(ciphertext,shift);
                Assert(pencil.TrialShift(ciphertext)==shift && pencil.Reading(ciphertext)=="ATTACK AT 0600. ZEBRA!",
                    "The paper wheel applies every chosen shift and preserves numbers and punctuation: "+shift);
            }
            pencil.SetShift("ABC",-1);
            Assert(pencil.key=="25" && pencil.Reading("ABC")=="BCD","The paper wheel wraps backwards from zero");
            pencil.SetShift("ABC",26);
            Assert(pencil.key=="0" && pencil.Reading("ABC")=="ABC","The paper wheel wraps forwards to zero");
            pencil.transcription="My separate transcription";
            pencil.SetShift("DWWDFN",3);
            var wheelCopy=JsonUtility.FromJson<PaperAttempt>(JsonUtility.ToJson(pencil.Copy()));
            pencil.SetShift("DWWDFN",4);
            Assert(wheelCopy.key=="3" && wheelCopy.guesses=="ATTACK" &&
                pencil.transcription=="My separate transcription","Copied and saved wheel drafts are independent and preserve handwritten transcription");
            var poly=new PaperAttempt{method=PaperMethod.Vigenere,width=5};
            poly.SetGuess("LXFOPV 0600 EFRNHR!",0,'A');
            Assert(poly.Reading("LXFOPV 0600 EFRNHR!")=="A____K 0600 ____W_!",
                "Repeating-key pencil guesses use letter positions, skipping spaces and digits");
            poly.key="LEMON";Assert(poly.Apply("LXFOPV 0600 EFRNHR!",out _) &&
                poly.Reading("LXFOPV 0600 EFRNHR!")=="ATTACK 0600 ATDAWN!","Chosen Vigenere key produces an attachable reading");
            string prior=poly.guesses;poly.key="B4D";
            Assert(!poly.Apply("LXFOPV 0600 EFRNHR!",out _)&&poly.guesses==prior,"Invalid trial keys preserve the draft");
            var pattern=new PaperAttempt{pattern="ABA"};
            Assert(pattern.Matches("ABABA ABA").SequenceEqual(new[]{0,2,5}),"Highlighting includes overlapping groups and letter-only distances");
            var book=new CipherNotebook();var sheet=book.Worksheet(42);
            sheet.Current.notes="Column 2 looks useful";sheet.Current.key="OAK";sheet.Current.guesses="A__";
            sheet.NewDraft();sheet.Current.notes="Try another period";sheet.Current.width=3;
            Assert(sheet.attempts[0].notes=="Column 2 looks useful" && book.Worksheet(43).Current.notes=="",
                "Copying a draft and switching intercepts preserve independent reasoning");
            var restored=JsonUtility.FromJson<CipherNotebook>(JsonUtility.ToJson(book));
            Assert(restored.Worksheet(42).Current.width==3 && restored.Worksheet(42).attempts[0].key=="OAK" &&
                restored.Worksheet(42).Current.guesses=="A__","Paper attempts, active draft and guesses survive serialization");
            // These three methods have inline paper key fields; the ten bench instruments
            // and their dispatch handoff are covered by CodebreakerCipherChecks.
            foreach(OperationCipher cipher in new[]{OperationCipher.Caesar,OperationCipher.Vigenere,OperationCipher.Transposition})
            {
                var m=new MissionSimulation(9,cipher,"LEMON",new[]{2,0,3,1});
                Assert(!m.AssessReport(ValidReport()).Accepted,"Each cipher needs an actual captured order: "+cipher);
                m.PlaceComputer();m.ConnectCable();TrustEndpoints(m);m.EstablishRelay();m.Advance(3);
                string text=m.Captured[0].Ciphertext;
                var attempt=new PaperAttempt {method=cipher==OperationCipher.Caesar?PaperMethod.Shift:
                    cipher==OperationCipher.Vigenere?PaperMethod.Vigenere:PaperMethod.Columns,
                    key=cipher==OperationCipher.Caesar?"9":cipher==OperationCipher.Vigenere?"LEMON":"3 1 4 2",width=4};
                Assert(text!=MissionSimulation.OrderText && attempt.Apply(text,out _),"Mission carries a real solvable cipher: "+cipher);
                var report=ValidReport();report.Plaintext="DO NOT "+attempt.Reading(text);
                Assert(!m.AssessReport(report).Accepted,"Negated evidence remains invalid: "+cipher);
                report.Plaintext=attempt.Reading(text);
                Assert(m.Submit(report).Accepted&&m.SessionNumber==2 && m.Outcome==MissionOutcome.Active,
                    "Paper reading resolves a campaign round including compact transposition: "+cipher);
            }
        }

        private static void CheckComputerDesktop()
        {
            var power=new PowerBudget();power.TrySetPowered(0,true,out _);power.TrySetPowered(1,true,out _);
            var receiver=new ComputerDesktop(power,0);var transmitter=new ComputerDesktop(power,1);
            Assert(receiver.App==DesktopApp.Desktop&&!receiver.Locked,"Power-on starts at the desktop");
            receiver.Open(DesktopApp.Bash);
            Assert(receiver.Open(DesktopApp.Desktop)&&!receiver.Start(1,"ABC"),"Bash can return to the desktop; only crackers start searches");
            receiver.Open(DesktopApp.Caesar);
            Assert(!receiver.Start(1,"123 !?"),"A cracking attempt needs alphabetic ciphertext");
            const string plain="The quick brown fox jumps over the lazy dog.";
            string cipher=CaesarCipher.Transform(plain,7);
            Assert(!receiver.Start(17,cipher,out _) && !receiver.Locked && power.Used==2,"No key means no automatic search and no power reservation");
            Assert(!receiver.Start(17,cipher,"26",out _) && !receiver.Start(17,cipher,"-1",out _),"Out-of-range shifts are rejected");
            Assert(receiver.Start(17,cipher,"7",out _)&&receiver.Locked,"An explicit shift starts the dedicated key test");
            receiver.Advance(.5f);
            Assert(!receiver.Job.Complete&&!receiver.Open(DesktopApp.Bash),"An active test remains dedicated");
            transmitter.Open(DesktopApp.Vigenere);
            Assert(!transmitter.Start(18,"LXFOPVEFRNHR","LEMON",out _) && transmitter.Job==null && power.Used==7,
                "Concurrent key tests cannot exceed the shared power supply");
            receiver.Advance(2);
            Assert(receiver.Job.Complete&&receiver.Job.Candidates.Count==1&&receiver.Job.Candidates[0].Key=="7"&&
                receiver.Job.Candidates[0].Plaintext==plain && power.Used==2,"Caesar applies only the player's chosen shift");
            Assert(receiver.Locked&&!receiver.Open(DesktopApp.Desktop),"Completed test retains the dedicated PC until power-off");
            receiver.PowerOff();receiver.Open(DesktopApp.Caesar);receiver.Start(17,cipher,"3",out _);receiver.Advance(3);
            Assert(receiver.Job.Candidates.Count==1&&receiver.Job.Candidates[0].Plaintext!=plain&&receiver.Job.Candidates[0].Key=="3",
                "A wrong shift stays wrong; the tool does not correct or rank keys");
            receiver.PowerOff();
            Assert(!transmitter.Start(18,"LXFOPVEFRNHR","L3MON",out _),"Invalid Vigenere keywords are rejected");
            Assert(transmitter.Start(18,"LXFOPVEFRNHR","lemon",out _),"Player supplies the Vigenere keyword");
            transmitter.Advance(3);
            Assert(transmitter.Job.Candidates.Count==1&&transmitter.Job.Candidates[0].Plaintext=="ATTACKATDAWN",
                "Vigenere applies the supplied keyword without guessing period or shifts");
            var wrongKey=new CrackingJob(DesktopApp.Vigenere,20,"LXFOPVEFRNHR","OAK");wrongKey.Advance(3);
            Assert(wrongKey.Candidates.Count==1&&wrongKey.Candidates[0].Plaintext!="ATTACKATDAWN","Wrong Vigenere keywords are never auto-corrected");
            Assert(receiver.Open(DesktopApp.Scripts),"A free computer opens the Python notebook");
        }

        private static void CheckPowerBudget()
        {
            var m=new MissionSimulation();m.PlaceComputer();m.TogglePower();
            var hardware=new EquipmentLayout(m.Power);
            var receiver=new ComputerDesktop(m.Power,0);var transmitter=new ComputerDesktop(m.Power,1);
            hardware.PowerChanged+=(i,on)=>
            {
                if(i==0 && m.ReceiverPowered!=on)m.ToggleReceiverPower();
                if(i==1 && m.Powered!=on)m.TogglePower();
                if(!on)(i==0?receiver:transmitter).PowerOff();
            };
            hardware.PlugIn(0,0,out _);hardware.FlipSwitch(0,out _);
            hardware.Place(1,1,out _);hardware.PlugIn(1,1,out _);hardware.FlipSwitch(1,out _);
            Assert(m.Power.Used==2,"Two booted computers share the same supply and each draw one unit");
            m.ConnectReceiver(RadioChannel.Command);m.SetReceiverListening(true);
            DeskCommands.TryExecute("sniff",m,true,out _);
            Assert(m.Power.Used==9,"Repeated listening commands do not double charge the receiver");
            transmitter.Open(DesktopApp.Caesar);
            Assert(!transmitter.Start(1,"ABC","3",out var reason) && reason.Contains("Not enough power") &&
                !transmitter.Locked && m.ReceiverListening && m.Power.Used==9,
                "Caesar cannot run alongside listening, and denial leaves both machines unchanged");
            m.ConnectCable();TrustEndpoints(m);
            StationCommands.TryExecute("mitm 10.44.0.10 10.44.0.20",m,out reason);
            Assert(reason.Contains("Not enough power") && !m.RelayEstablished && !m.Listening && m.Power.Used==9,
                "Proxy and its recorder reserve power atomically; rejected insertion changes no route");
            Assert(!m.Power.TryStart(0,PowerActivity.Shell,out _) && m.Power.Used==9,
                "Bash/Python cannot bypass listening-versus-compute contention on the same PC");
            DeskCommands.TryExecute("power",m,true,out var status);
            Assert(status.Contains("9 / 10") && status.Contains("listening 7") && status.Contains("T-02"),
                "Power command exposes total, costs and each computer's current load");
            DeskCommands.TryExecute("sniff stop",m,true,out _);
            Assert(transmitter.Start(1,"ABC","3",out _) && m.Power.Used==7,"Stopping listening immediately makes room for a cracker");
            DeskCommands.TryExecute("sniff",m,true,out reason);
            Assert(reason.Contains("Not enough power") && !m.ReceiverListening && transmitter.Job.Steps==0,
                "Listening is also rejected when a cracker already owns the power");
            transmitter.Advance(30);
            Assert(m.Power.Used==2 && transmitter.Locked && m.SetReceiverListening(true),
                "Completion frees all five action units without discarding results or PC dedication");
            hardware.Unplug(0);
            Assert(m.Power.Used==1 && !m.ReceiverListening && transmitter.Job.Complete,
                "Unplug releases computer and recording power without clearing another machine's results");
            hardware.FlipSwitch(1,out _);hardware.FlipSwitch(1,out _);
            transmitter.Open(DesktopApp.Vigenere);
            Assert(transmitter.Start(2,"LXFOPVEFRNHR","LEMON",out _) && m.Power.Used==6,"Vigenere uses five units plus its computer");
            hardware.FlipSwitch(1,out _);
            Assert(m.Power.Used==0 && !transmitter.Locked,"Power switch cancels Vigenere and frees its full load");

            foreach(string teardown in new[]{"sniff stop","mitm stop","net disconnect","net tune 10.44.0.30","tunnel revoke 10.44.0.10","power-off","deadline","report"})
            {
                var mission=ReadyMission();
                Assert(mission.Power.Used==9,"A single computer and recording proxy use nine units");
                mission.ToggleReceiverPower();
                Assert(mission.Power.Used==10,"The exact ten-unit limit is allowed");
                Assert(!mission.SetReceiverListening(true) && mission.Power.Used==10,"Overload cannot start a disconnected receiver");
                mission.SetForwarding(false);mission.Advance(14);
                if(teardown=="power-off")mission.TogglePower();
                else if(teardown=="deadline")mission.Advance(MissionSimulation.Deadline);
                else if(teardown=="report")mission.Submit(ValidReport());
                else StationCommands.TryExecute(teardown,mission,out _);
                int expected=teardown=="deadline"||teardown=="report"?10:teardown=="sniff stop"?3:teardown=="power-off"?1:2;
                Assert(mission.Power.Used==expected && (mission.Listening==(teardown=="deadline"||teardown=="report")),"Network teardown releases the correct power: "+teardown);
                if(teardown=="deadline")Assert(mission.Delivered.All(p=>p.SessionNumber<mission.SessionNumber || p.Forwarded),"Round boundary flushes old held packets before capturing new traffic");
                else if(teardown!="sniff stop")Assert(mission.PendingPackets==0,"Teardown drains held delivery: "+teardown);
            }
            var shell=new PowerBudget();shell.TrySetPowered(0,true,out _);shell.TrySetPowered(1,true,out _);
            Assert(shell.TryStart(0,PowerActivity.Shell,out _) && !shell.TryStart(1,PowerActivity.Shell,out _) && shell.Used==7,
                "Concurrent shells share the same budget");
            shell.Stop(0,PowerActivity.Shell);
            Assert(shell.TryStart(1,PowerActivity.Shell,out _) && shell.Used==7,"Completed shell releases power for the next computer");
            shell.TrySetPowered(1,false,out _);
            Assert(shell.Used==1 && new MissionSimulation().Power.Used==0,"Shutdown and a new operation retain no stale reservations");
            var passive=new MissionSimulation();passive.ToggleReceiverPower();passive.ConnectReceiver(RadioChannel.Command);
            passive.SetReceiverListening(true);passive.ConnectReceiver(RadioChannel.Command);
            Assert(passive.Power.Used==8 && passive.ReceiverListening,"Reconnecting to the same receiver channel preserves its existing load");
            passive.Paused=true;passive.Advance(60);
            Assert(passive.Power.Used==8 && passive.Elapsed==0,"Pausing time does not free an active recorder's power");
            passive.ConnectReceiver(RadioChannel.Logistics);
            Assert(passive.Power.Used==1 && !passive.ReceiverListening,"Retuning the receiver frees its recording power");
            passive.SetReceiverListening(true);passive.DisconnectReceiver();
            Assert(passive.Power.Used==1 && !passive.ReceiverListening,"Receiver disconnect frees recording but retains computer power");
        }

        private static void CheckEquipmentLayout()
        {
            var hardware=new EquipmentLayout();
            Assert(hardware.Bay(0)==0 && hardware.Bay(1)==-1 && !hardware.Powered(0) && !hardware.Plugged(0), "Computer on bench is unpowered; second computer starts in storage");
            Assert(!hardware.FlipSwitch(0,out _) && !hardware.FlipSwitch(1,out _), "Switches cannot bypass missing plug or mounting bay");
            Assert(!hardware.PlugIn(1,0,out _) && !hardware.PlugIn(0,1,out _), "Power leads require a matching occupied bay");
            Assert(!hardware.Place(1,0,out _) && hardware.Bay(1)==-1, "Occupied bay rejects a second computer without losing it");
            Assert(hardware.Place(1,1,out _) && hardware.PlugIn(0,0,out _) && hardware.PlugIn(1,1,out _), "Both independent computers can be installed and plugged in");
            int events=0;hardware.PowerChanged+=(i,on)=>events++;
            Assert(hardware.FlipSwitch(0,out _) && hardware.FlipSwitch(1,out _) && hardware.Powered(0) && hardware.Powered(1), "Each physical switch controls its own electrical circuit");
            Assert(!hardware.Store(1,out _) && !hardware.Place(1,2,out _), "Connected equipment cannot be lifted or moved through its cable");
            hardware.Unplug(1);
            Assert(hardware.Powered(0) && !hardware.Powered(1) && events==3, "Unplug cuts only that computer and emits one power-loss event");
            hardware.Unplug(1);
            Assert(events==3, "Repeated unplug does not repeat shutdown");
            Assert(hardware.Store(1,out _) && hardware.Occupant(1)==-1, "Removing a computer frees its bay");
            Assert(hardware.Place(1,2,out _) && hardware.PlugIn(1,2,out _) && !hardware.Powered(1), "Reinstalled computer requires a fresh deliberate switch operation");
            hardware.FlipSwitch(1,out _);hardware.FlipSwitch(1,out _);
            Assert(hardware.Plugged(1) && !hardware.Powered(1) && hardware.Powered(0), "Switching off retains its physical cable without disturbing the listener");
            var stored = new EquipmentLayout();
            Assert(!stored.Store(0,1,out _) && stored.Bay(0)==0, "Occupied trolley rejects storage without losing the carried computer");
            stored.Place(1,1,out _);
            Assert(stored.Store(0,1,out _) && stored.Storage(0)==1 && stored.Bay(0)==-1,
                "Either computer can be removed onto the chosen empty trolley");
            var mission=new MissionSimulation();mission.PlaceComputer();mission.TogglePower();
            var layout=new EquipmentLayout(mission.Power);
            layout.PowerChanged+=(i,on)=> { if(i==0 && mission.ReceiverPowered!=on)mission.ToggleReceiverPower(); if(i==1 && mission.Powered!=on)mission.TogglePower(); };
            layout.PlugIn(0,0,out _);layout.FlipSwitch(0,out _);
            mission.ConnectReceiver(RadioChannel.Command);mission.SetReceiverListening(true);mission.Advance(14);
            layout.Place(1,1,out _);layout.PlugIn(1,1,out _);layout.FlipSwitch(1,out _);
            mission.SetReceiverListening(false);
            mission.ConnectCable();TrustEndpoints(mission);mission.EstablishRelay();mission.SetForwarding(false);mission.Advance(34);
            mission.SetListening(false);mission.SetReceiverListening(true);
            layout.Unplug(1);layout.Store(1,out _);int count=mission.TunnelCaptures.Count;mission.Advance(12);
            Assert(mission.ReceiverListening && mission.TunnelCaptures.Count>count && !mission.Powered && mission.PendingPackets==0,
                "Physical transmitter removal releases held delivery and continuous receiver capture survives");
        }

        private static async Task CheckRuntime()
        {
            string directory = Path.GetFullPath("Temp/CodebreakerChecks/" + Guid.NewGuid().ToString("N"));
            using (var runtime = new TerminalRuntime(directory))
            {
                await runtime.ProbeAsync();
                Assert(runtime.Available, "Isolated Bash/Python runtime starts");
                File.WriteAllText(Path.Combine(directory,"scripts","check_methods.py"),@"from cipher_tools import decrypt
assert decrypt('caesar','DWWDFN',3) == 'ATTACK'
assert decrypt('atbash','ZGGZXP') == 'ATTACK'
assert decrypt('railfence','WECRLTEERDSOEEFEAOCAIVDEN',rails=3) == 'WEAREDISCOVEREDFLEEATONCE'
assert decrypt('affine','IHHWVCSWFRCP',a=5,b=8) == 'AFFINECIPHER'
assert decrypt('substitution','ZGGZXP',mapping='ZYXWVUTSRQPONMLKJIHGFEDCBA') == 'ATTACK'
assert decrypt('columns','TK00AAA6TCT0',order=[3,1,2]) == 'ATTACKAT0600'
assert decrypt('vigenere','LXFOPVEFRNHR','LEMON') == 'ATTACKATDAWN'
assert decrypt('playfair','GATLMZCLRQXA','MONARCHY') == 'INSTRUMENTSX'
assert decrypt('xor','40 40 40',reference='40 40 40',known='ABC') == 'ABC'
print('PYTHON_CIPHER_VECTORS_OK')
");
                var aesKey=AesCipher.ParseKey("000102030405060708090a0b0c0d0e0f");
                string aesEnvelope=AesCipher.Encrypt(MissionSimulation.OrderText,aesKey);
                File.WriteAllText(Path.Combine(directory,"scripts","check_aes.py"),@"from aes_core import encrypt_block, decrypt_block, decrypt_message
from cipher_tools import decrypt
key = bytes.fromhex('000102030405060708090a0b0c0d0e0f')
plain = bytes.fromhex('00112233445566778899aabbccddeeff')
cipher = bytes.fromhex('69c4e0d86a7b0430d8cdb78070b4c55a')
assert encrypt_block(plain,key) == cipher
assert decrypt_block(cipher,key) == plain
message = '"+aesEnvelope+@"'
assert decrypt('aes', message, key.hex()) == '"+MissionSimulation.OrderText+@"'
try:
    decrypt_message(message, '00'*16)
except ValueError:
    pass
else:
    raise AssertionError('Wrong key accepted')
print('AES_PYTHON_OK')
");
                var aesResult=await runtime.RunAsync("python3 scripts/check_aes.py");
                Assert(aesResult.ExitCode==0 && aesResult.Output.Contains("AES_PYTHON_OK"),"AES Python rounds and C# envelope interoperability: "+aesResult.Output);
                var oracleMission=new MissionSimulation(cipher:OperationCipher.Aes,randomSeed:771);
                oracleMission.PlaceComputer();oracleMission.ConnectCable();oracleMission.SetEndpointTrust("falcon",true);oracleMission.SetEndpointTrust("wolf",true);
                oracleMission.EstablishRelay();oracleMission.Advance(3);oracleMission.SetListening(false);
                var oraclePacket=oracleMission.Captured[0];runtime.Capture(oraclePacket);runtime.Select(oraclePacket);runtime.PaddingOracle=oracleMission.OracleRequest;
                using(var cleanWorkspace=new TerminalRuntime(Path.Combine(directory,"oracle-clean-workspace")))
                {
                    cleanWorkspace.Capture(oraclePacket);cleanWorkspace.Select(oraclePacket);
                    var privateFlags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                    var privatePuzzle=typeof(MissionSimulation).GetField("puzzle",privateFlags).GetValue(oracleMission);
                    byte[] processKey=(byte[])typeof(CipherPuzzle).GetField("aesKey",privateFlags).GetValue(privatePuzzle);
                    var forbidden=new[]{AesCipher.Hex(processKey),Convert.ToBase64String(processKey),MissionSimulation.OrderText}
                        .Concat(AesCipher.OracleBlocks(oraclePacket.Ciphertext).Skip(1).Select(b=>AesCipher.Hex(AesCipher.DecryptBlock(b,processKey)))).ToArray();
                    Assert(Directory.GetFiles(cleanWorkspace.Workspace,"*",SearchOption.AllDirectories)
                        .All(path=>!forbidden.Any(secret=>File.ReadAllText(path).Contains(secret))),
                        "Fresh player workspace exposes neither the live key, CBC intermediates nor a precomputed order");
                }
                File.WriteAllText(Path.Combine(directory,"scripts","check_oracle.py"),@"from pathlib import Path
from padding_oracle import OracleClient, recover_message, split_blocks
message = Path('captures/selected.txt').read_text()
blocks = split_blocks(message)
def forge(original, guess, padding):
    return original ^ guess ^ padding
client = OracleClient()
reading = recover_message(message, client, forge, range(1,len(blocks)))
assert reading == '"+MissionSimulation.OrderText+@"'
assert client.queries > 1000
print('ORACLE_PYTHON_OK')
");
                var oracleResult=await runtime.RunAsync("python3 scripts/check_oracle.py");
                Assert(oracleResult.ExitCode==0 && oracleResult.Output.Contains("ORACLE_PYTHON_OK"),"Python recovers CBC plaintext using boolean endpoint responses only: "+oracleResult.Output);
                Assert(oracleMission.OracleQueries(oraclePacket.Id)>1000,"Python probes reach the real simulated endpoint");
                oracleMission.SpendOracleTime();
                Assert(oracleMission.Elapsed>30,"Oracle probes spend mission time");
                string priorReading=runtime.ReadDecryption();
                runtime.SaveScript(CipherPython.AesTemplate,"methods.py");
                int beforeTemplate=oracleMission.OracleQueries(oraclePacket.Id);
                var unfinished=await runtime.RunAsync("python3 scripts/methods.py");
                Assert(unfinished.ExitCode!=0 && oracleMission.OracleQueries(oraclePacket.Id)==beforeTemplate && runtime.ReadDecryption()==priorReading,
                    "Unedited oracle template cannot probe or create a supplied answer");
                runtime.SaveScript(CipherPython.AesTemplate.Replace("BLOCKS = []","BLOCKS = [1]"),"methods.py");
                var wrongFormula=await runtime.RunAsync("python3 scripts/methods.py");
                Assert(wrongFormula.ExitCode!=0 && wrongFormula.Output.Contains("confirmed candidates") && runtime.ReadDecryption()==priorReading,
                    "Incorrect XOR formula fails without replacing evidence");
                runtime.SaveScript(CipherPython.AesTemplate.Replace("BLOCKS = []","BLOCKS = [1]")
                    .Replace("return original ^ guess  # TODO: include the desired padding","return original ^ guess ^ padding"),"methods.py");
                var partialOracle=await runtime.RunAsync("python3 scripts/methods.py");
                Assert(partialOracle.ExitCode!=0 && partialOracle.Output.Contains("Partial recovery saved") && runtime.ReadDecryption()==priorReading,
                    "Partial Python recovery records progress but cannot file a complete order");
                oracleMission.Advance(oracleMission.SessionDuration);
                var archivedOracle=await runtime.RunAsync("python3 scripts/check_oracle.py");
                Assert(archivedOracle.ExitCode!=0 && archivedOracle.Output.Contains("Archived or missing intercept"),
                    "Python cannot query a captured endpoint after its session changes");
                var endingEnvelopes=Enumerable.Range(1,16).Select(p=>AesCipher.EncryptOracle(new string('X',16-p),aesKey)).ToArray();
                var endingEndpoints=endingEnvelopes.Select(e=>new PaddingOracle(e,b=>AesCipher.DecryptBlock(b,aesKey))).ToArray();
                File.WriteAllLines(Path.Combine(directory,"captures","padding-cases.txt"),endingEnvelopes);
                runtime.PaddingOracle=request=>{
                    var f=request.Split(' ');
                    return string.Concat(endingEndpoints[int.Parse(f[0])-1].Query(f[2],f[3].Split(',')).Select(v=>v?"1":"0"));
                };
                File.WriteAllText(Path.Combine(directory,"scripts","check_endings.py"),@"from pathlib import Path
from padding_oracle import OracleClient, recover_message
for padding, message in enumerate(Path('captures/padding-cases.txt').read_text().splitlines(), 1):
    client = OracleClient(packet=padding, session=1)
    recovered = recover_message(message, client, lambda a,g,p: a ^ g ^ p, [1])
    assert recovered == 'X' * (16-padding), (padding, recovered)
print('ALL_16_PYTHON_PADDING_ENDINGS_OK')
");
                var endings=await runtime.RunAsync("python3 scripts/check_endings.py");
                Assert(endings.ExitCode==0 && endings.Output.Contains("ALL_16_PYTHON_PADDING_ENDINGS_OK"),
                    "Python confirms false positives for every PKCS#7 ending, including full padding: "+endings.Output);
                foreach(var oracleFile in Directory.GetFiles(Path.Combine(directory,"captures")))File.Delete(oracleFile);
                var allMethods=await runtime.RunAsync("python3 scripts/check_methods.py");
                Assert(allMethods.ExitCode==0 && allMethods.Output.Contains("PYTHON_CIPHER_VECTORS_OK"),"Player Python instruments match independent cipher vectors: "+allMethods.Output);
                var passive = new MissionSimulation();
                passive.ToggleReceiverPower(); passive.ConnectReceiver(RadioChannel.Command); passive.SetReceiverListening(true);
                passive.TunnelObserved += runtime.CaptureTunnel;
                passive.Advance(14);
                var metadata = await runtime.RunAsync("cat captures/tunnel_*.meta.txt");
                Assert(metadata.ExitCode == 0 && metadata.Output.Contains("PAYLOAD:") && !metadata.Output.Contains(MissionSimulation.OrderText) &&
                    !metadata.Output.Contains(CaesarCipher.Transform(MissionSimulation.OrderText, passive.Shift)) &&
                    !File.Exists(Path.Combine(directory, "captures/selected.txt")),
                    "Passive workspace exports metadata only, never a selectable inner payload or recoverable order");
                Assert(metadata.Output.Contains("FROM IP: "+NetworkMap.FalconAddress) &&
                    metadata.Output.Contains("FROM IP: "+NetworkMap.WolfAddress) &&
                    File.ReadAllText(Path.Combine(directory,"network-map.txt")).Contains(NetworkMap.SupplyAddress),
                    "Metadata preserves both IP directions and the shared workspace includes the map address book");
                var m = ReadyMission();
                runtime.Capture(m.Captured[0]);
                Assert(File.ReadAllText(Path.Combine(directory,"captures/intercept_001.meta.txt")).Contains("TO IP: "+NetworkMap.WolfAddress),
                    "Inner-message captures retain destination IP metadata");
                runtime.Select(m.Captured[0]);
                var missingKey=await runtime.RunAsync("python3 scripts/crack.py");
                Assert(missingKey.ExitCode!=0 && !File.Exists(Path.Combine(directory,"notes/decrypted.txt")),"Starter script requires an analyzed shift before writing evidence");
                runtime.SaveScript(TerminalRuntime.StarterScript.Replace("SHIFT = None","SHIFT = 7"));
                var crack = await runtime.RunAsync("python3 scripts/crack.py");
                Assert(crack.ExitCode == 0 && crack.Output.Contains(MissionSimulation.OrderText), "Editable Python cracks real captured ciphertext");
                var varied = Enumerable.Range(0, 16).Select(seed => new MissionSimulation(randomSeed: seed, randomSessions: true))
                    .First(mission => mission.SessionChannel != RadioChannel.Command);
                varied.PlaceComputer(); varied.Tune(varied.SessionChannel); varied.ConnectCable();
                TrustEndpoints(varied); varied.EstablishRelay(); varied.Advance(3);
                runtime.Capture(varied.Captured[0]); runtime.Select(varied.Captured[0]);
                var variedCrack = await runtime.RunAsync("python3 scripts/crack.py");
                Assert(variedCrack.ExitCode == 0 && varied.VerifyOrderReading(runtime.ReadDecryption()).Correct &&
                    varied.AssessReport(CurrentReport(varied)).Accepted,
                    "Real Python decrypts a varied order captured outside the legacy command circuit");
                const string vigenerePlain="ATTACK AT 0600. HOLD EAST RIDGE.";
                runtime.Select(new Transmission { Ciphertext=VigenereCipher.Transform(vigenerePlain,"LEMON") });
                string previous=runtime.ReadDecryption();
                runtime.SaveScript(TerminalRuntime.VigenereScript);
                var emptyKeyword=await runtime.RunAsync("python3 scripts/crack.py");
                Assert(emptyKeyword.ExitCode!=0 && runtime.ReadDecryption()==previous,"Vigenere Python template requires the player's keyword and preserves existing evidence on failure");
                runtime.SaveScript(TerminalRuntime.VigenereScript.Replace("KEYWORD = ''","KEYWORD = 'L3MON'"));
                var invalidKeyword=await runtime.RunAsync("python3 scripts/crack.py");
                Assert(invalidKeyword.ExitCode!=0 && runtime.ReadDecryption()==previous,"Invalid Python keywords cannot silently generate a reading");
                runtime.SaveScript(TerminalRuntime.VigenereScript.Replace("KEYWORD = ''","KEYWORD = 'lemon'"));
                var vigenere=await runtime.RunAsync("python3 scripts/crack.py");
                Assert(vigenere.ExitCode==0 && runtime.ReadDecryption().Trim()==vigenerePlain,"Edited Vigenere template applies the supplied keyword without advancing it on digits or spaces");
                var write = await runtime.RunAsync("printf 'ALDER BRIDGE' > notes/decrypted.txt; cat notes/decrypted.txt");
                Assert(write.ExitCode == 0 && runtime.ReadDecryption() == "ALDER BRIDGE", "Bash writes importable evidence files");
                var quote = await runtime.RunAsync("python3 -c 'print(\"quoted value\")'");
                Assert(quote.ExitCode == 0 && quote.Output.Contains("quoted value"), "Nested shell quotation survives process arguments");
                var invalid = await runtime.RunAsync("python3 -c 'invalid python ???'");
                Assert(invalid.ExitCode != 0 && invalid.Output.Contains("SyntaxError"), "Python errors return to terminal");
                var verbose = await runtime.RunAsync("python3 -c 'print(\"X\" * 1000000, end=\"\")'");
                Assert(verbose.ExitCode == 0 && verbose.Output.Length < 49000 && verbose.Output.Contains("Output limited"),
                    "Large output without line breaks is bounded");
                var privateRead = await runtime.RunAsync("test ! -e /home && test ! -e /mnt/storage");
                Assert(privateRead.ExitCode == 0, "Host home and storage are absent from sandbox");
                var network = await runtime.RunAsync("python3 -c 'import socket; from pathlib import Path; assert {n for _,n in socket.if_nameindex()} == {\"lo\"}; assert len(Path(\"/proc/net/route\").read_text().splitlines()) == 1; print(\"NETWORK_NAMESPACE_OFFLINE\")'");
                Assert(network.ExitCode == 0 && network.Output.Contains("NETWORK_NAMESPACE_OFFLINE"), "Real network is isolated without contacting any target");
                var infinite = await runtime.RunAsync("sleep 20");
                Assert(infinite.TimedOut, "Hanging commands are terminated");
                using (var second = new TerminalRuntime(directory, false))
                {
                    await second.ProbeAsync();
                    var slowCommand = runtime.RunAsync("sleep 1; printf receiver > notes/receiver.txt");
                    var otherCommand = await second.RunAsync("printf transmitter > notes/transmitter.txt");
                    Assert(otherCommand.ExitCode == 0 && !slowCommand.IsCompleted, "Second computer executes while the first shell is busy");
                    await slowCommand;
                    var shared = await second.RunAsync("cat notes/receiver.txt notes/transmitter.txt");
                    Assert(shared.Output == "receivertransmitter", "Independent shells share dispatch files without resetting them");
                }
            }
        }

        private static void TrustEndpoints(MissionSimulation mission)
        {
            mission.SetEndpointTrust(MissionSimulation.FirstEndpoint(mission.TunedChannel), true);
            mission.SetEndpointTrust(NetworkMap.Second(mission.TunedChannel).Id, true);
        }

        private static void CheckAddressing()
        {
            var m = new MissionSimulation();
            Assert(NetworkMap.Endpoints.Select(e=>e.Address).Distinct().Count()==NetworkMap.Endpoints.Count &&
                NetworkMap.Hosts.All(e=>m.Sites.Any(site=>site.Name==e.Site)),
                "Every network endpoint has a unique IP and a location on the battlefield map");
            var office = UnityEngine.Object.FindFirstObjectByType<ModeledOffice>();
            var labels = office.Find(OfficeAction.Map).GetComponentsInChildren<TextMesh>();
            Assert(NetworkMap.Endpoints.All(e=>labels.Count(label=>label.text.Contains(e.Address+"\n") || label.text.EndsWith(e.Address))==1),
                "Saved wall map labels show each address exactly once, including FALCON command post");
            m.PlaceComputer(); m.ToggleReceiverPower();
            DeskCommands.TryExecute("net scan",m,true,out var scan);
            Assert(NetworkMap.Endpoints.All(e=>scan.Contains(e.Address) && scan.Contains(e.Callsign)) && !m.Started,
                "Scan discovers the map's IPs and callsigns without starting mission time");
            foreach (var input in new[]{"command","falcon","127.0.0.1","10.44.0.999","10.44.0.99",NetworkMap.CodebreakerAddress})
            {
                DeskCommands.TryExecute("net connect "+input,m,true,out _);
                StationCommands.TryExecute("net connect "+input,m,out _);
                Assert(!m.ReceiverConnected && !m.CableConnected,"Unknown, local or named destination cannot connect: "+input);
            }
            StationCommands.TryExecute("net connect "+NetworkMap.WolfAddress,m,out _);
            Assert(m.CableConnected && m.TunedChannel==RadioChannel.Command,"WOLF is a directly selectable network host");
            StationCommands.TryExecute("net connect "+NetworkMap.SupplyAddress,m,out _);
            DeskCommands.TryExecute("net connect "+NetworkMap.FalconAddress,m,true,out _);
            Assert(m.TunedChannel==RadioChannel.Logistics && m.ReceiverChannel==RadioChannel.Command,
                "Receiver and proxy independently connect through map IPs");
            StationCommands.TryExecute("tunnel trust "+NetworkMap.FalconAddress,m,out _);
            Assert(!m.TunnelTrusted && !m.EndpointTrust(RadioChannel.Logistics,"supply"),
                "An IP on the other circuit cannot authorize the current endpoint");
            StationCommands.TryExecute("tunnel trust "+NetworkMap.SupplyAddress,m,out _);
            StationCommands.TryExecute("tunnel trust "+NetworkMap.WolfAddress,m,out _);
            StationCommands.TryExecute("mitm "+NetworkMap.SupplyAddress+" "+NetworkMap.SupplyAddress,m,out _);
            Assert(!m.RelayEstablished,"Proxy rejects identical IPs instead of treating them as two peers");
            StationCommands.TryExecute("mitm "+NetworkMap.WolfAddress+" "+NetworkMap.SupplyAddress,m,out _);
            m.Advance(7);
            Assert(m.Captured.Count==1 && m.Captured[0].SenderAddress==NetworkMap.SupplyAddress &&
                m.Captured[0].RecipientAddress==NetworkMap.WolfAddress,"Reversed IP pair inserts logistics proxy and preserves packet direction");
            m.SetForwarding(false);
            StationCommands.TryExecute("net connect 10.44.0.999",m,out _);
            StationCommands.TryExecute("tunnel revoke "+NetworkMap.FalconAddress,m,out _);
            Assert(m.RelayEstablished && m.TunnelTrusted && !m.Forwarding && m.TunedChannel==RadioChannel.Logistics,
                "Invalid IP operations leave an active proxy, circuit, trust and hold settings intact");
            StationCommands.TryExecute("tunnel inspect",m,out var inspection);
            Assert(inspection.Contains(NetworkMap.SupplyAddress) && inspection.Contains(NetworkMap.WolfAddress) &&
                inspection.Contains(NetworkMap.CodebreakerAddress),"Tunnel inspection shows both peer IPs and the actual proxy address");
        }

        private static void CheckLiveTraffic()
        {
            foreach (var a in NetworkMap.Hosts) foreach (var b in NetworkMap.Hosts)
                Assert(NetworkMap.TryPair(a.Address,b.Address,out var pair)==(a!=b) &&
                    (a==b || NetworkMap.MatchesPair(pair,b.Address,a.Address)),"All distinct hosts have a bidirectional circuit");
            MissionSimulation Receiver(int seed)
            {
                var mission=new MissionSimulation(randomSeed:seed,randomTraffic:true);
                mission.ToggleReceiverPower();mission.ConnectReceiver(NetworkMap.FalconAddress);mission.SetReceiverListening(true);
                return mission;
            }
            var live=Receiver(1944);var slow=Receiver(1944);
            live.Advance(180);for(int i=0;i<180;i++)slow.Advance(1);
            Assert(live.Delivered.Select(p=>p.Id+":"+p.SentAt+":"+p.SenderAddress+":"+p.RecipientAddress+":"+p.Ciphertext)
                .SequenceEqual(slow.Delivered.Select(p=>p.Id+":"+p.SentAt+":"+p.SenderAddress+":"+p.RecipientAddress+":"+p.Ciphertext)),
                "Random traffic and repetition timing are independent of frame size");
            Assert(live.TunnelCaptures.Count>5 && live.TunnelCaptures.All(p=>p.SenderAddress==NetworkMap.FalconAddress || p.RecipientAddress==NetworkMap.FalconAddress),
                "Host listening captures only that host in both directions across every peer");
            Assert(live.Delivered.Any(p=>NetworkMap.MatchesPair(RadioChannel.FalconSupply,p.SenderAddress,p.RecipientAddress)) &&
                live.Delivered.Any(p=>p.SenderAddress==NetworkMap.HubAddress || p.RecipientAddress==NetworkMap.HubAddress) &&
                live.Delivered.Select(p=>p.Ciphertext).Distinct().Count()>8,"Traffic varies and includes conversations that bypass the main hub");
            Assert(live.TunnelCaptures.SelectMany(p=>new[]{p.SenderAddress,p.RecipientAddress}).Distinct().Count()==5,
                "The selected host talks to the hub and all other remote hosts over time");
            var alternate=Receiver(617);alternate.Advance(180);
            Assert(!live.Delivered.Select(p=>p.SentAt+":"+p.Ciphertext).SequenceEqual(alternate.Delivered.Select(p=>p.SentAt+":"+p.Ciphertext)),
                "A different seed changes conversations and timing");
            var snapshot=live.TakeSnapshot(true);string saved=snapshot.Text;int count=snapshot.Frames.Count;
            live.Advance(60);
            Assert(snapshot.Frames.Count==count && snapshot.Text==saved && live.CaptureHistory.Count>count && live.ReceiverListening,
                "A saved snapshot stays fixed while the network and recorder continue");
            Assert(snapshot.Frames.All(f=>f.Payload==null) && !snapshot.Text.Contains(MissionSimulation.OrderText),
                "Passive snapshots cannot reveal inner cipher payloads");
            live.SetReceiverListening(false);int recorded=live.CaptureHistory.Count,delivered=live.Delivered.Count;
            live.Advance(60);
            Assert(live.CaptureHistory.Count==recorded && live.Delivered.Count>delivered && live.Elapsed==300,
                "Stopping capture preserves its history while hosts continue sending and delivering");
            float resumed=live.Elapsed;live.SetReceiverListening(true);live.Advance(60);
            Assert(live.CaptureHistory.Count>recorded && live.CaptureHistory.Skip(recorded).All(f=>f.SentAt>resumed),
                "Resuming records future packets without recovering traffic missed while stopped");
            foreach(var host in NetworkMap.Hosts)
            {
                live.ConnectReceiver(host.Address);
                Assert(live.ReceiverAddress==host.Address && live.ReceiverConnected && !live.ReceiverListening,
                    "Every host, including the main hub, can be selected independently");
            }
            var proxy=new MissionSimulation(randomTraffic:true);proxy.PlaceComputer();
            StationCommands.TryExecute("net connect 10.44.0.10 10.44.0.30",proxy,out _);
            StationCommands.TryExecute("tunnel trust 10.44.0.10",proxy,out _);
            StationCommands.TryExecute("tunnel trust 10.44.0.30",proxy,out _);
            StationCommands.TryExecute("mitm 10.44.0.30 10.44.0.10",proxy,out _);
            Assert(proxy.TunedChannel==RadioChannel.FalconSupply && proxy.RelayEstablished,"Any chosen remote pair supports trusted interception");
            proxy.QueueOrder(1,RadioChannel.FalconSupply,"falcon","supply","STORES CHECK.");
            proxy.QueueOrder(3,RadioChannel.FalconSupply,"supply","falcon","STORES ACKNOWLEDGED.");
            proxy.SetForwarding(false);proxy.Advance(4);
            Assert(proxy.Captured.Count>=2 && proxy.Captured.All(p=>p.Channel==RadioChannel.FalconSupply) && proxy.PendingPackets>=2,
                "An arbitrary proxy circuit records and holds both directions without intercepting other conversations");
            var inner=proxy.TakeSnapshot(false);proxy.SetForwarding(true);
            Assert(inner.Frames.All(f=>f.Payload!=null) && proxy.PendingPackets==0,"Proxy snapshots retain inner cipher messages after forwarding");
            StationCommands.TryExecute("tunnel revoke 10.44.0.30",proxy,out _);
            Assert(!proxy.RelayEstablished && !proxy.TunnelTrusted,"Revocation also tears down an arbitrary circuit");
        }

        private static void CheckTunnelAuthentication()
        {
            var m = new MissionSimulation();
            DeskCommands.TryExecute("tunnel trust 10.44.0.10", m, false, out _);
            Assert(!m.EndpointTrust(RadioChannel.Command, "falcon"), "Offline endpoint administration is rejected");
            m.PlaceComputer();
            DeskCommands.TryExecute("tunnel trust 10.44.0.10", m, false, out _);
            Assert(!m.TunnelTrusted, "Endpoint administration requires a connected circuit");
            m.ConnectCable();
            DeskCommands.TryExecute("tunnel inspect", m, false, out var inspection);
            Assert(inspection.Contains("REJECTED") && !m.Started, "Inspection reports rejected proxy identity without starting the clock");
            StationCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", m, out var rejected);
            Assert(rejected.Contains("HANDSHAKE REJECTED") && !m.EstablishRelay() && !m.Started,
                "An untrusted proxy cannot bypass authentication through CLI or simulation API");
            DeskCommands.TryExecute("tunnel trust 10.44.0.30", m, false, out _);
            DeskCommands.TryExecute("tunnel trust 10.44.0.10 extra", m, false, out _);
            Assert(!m.EndpointTrust(RadioChannel.Command, "falcon") && !m.EndpointTrust(RadioChannel.Command, "supply"),
                "Wrong endpoint and malformed commands cannot alter trust");
            m.ToggleReceiverPower(); m.ConnectReceiver(RadioChannel.Command);
            DeskCommands.TryExecute("tunnel trust 10.44.0.10", m, true, out _);
            Assert(!m.EndpointTrust(RadioChannel.Command, "falcon"), "Passive receiver has no endpoint administration access");
            m.SetReceiverListening(true); m.Advance(14);
            Assert(m.TunnelCaptures.Count == 2 && m.Captured.Count == 0 && m.Delivered.Count == 3 && !m.AssessReport(ValidReport()).Accepted,
                "Passive captures expose envelopes in both directions, preserve delivery, and cannot authenticate a guessed report");
            DeskCommands.TryExecute("TUNNEL TRUST 10.44.0.10", m, false, out _);
            Assert(!m.TunnelTrusted && !m.EstablishRelay(), "One trusted endpoint is insufficient for the two tunnel legs");
            DeskCommands.TryExecute("tunnel trust 10.44.0.20", m, false, out _);
            Assert(m.TunnelTrusted && !m.RelayEstablished && m.Captured.Count == 0,
                "Endpoint trust alone neither inserts a proxy nor reveals previously captured envelopes");
            m.SetReceiverListening(false);
            StationCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", m, out _);
            m.SetForwarding(false); m.Advance(34);
            Assert(m.Captured.Count == 1 && m.PendingPackets == 1 && m.Captured[0].Ciphertext != MissionSimulation.OrderText &&
                CaesarCipher.Transform(m.Captured[0].Ciphertext, -m.Shift) == MissionSimulation.OrderText,
                "Trusted proxy exposes only future inner cipher messages; cipher analysis is still required");
            var held = m.Captured[0];
            DeskCommands.TryExecute("tunnel trust 10.44.0.20", m, false, out _);
            Assert(!m.Forwarding && m.PendingPackets == 1, "Repeated trust commands preserve held traffic");
            m.SetListening(false); m.SetReceiverListening(true);
            DeskCommands.TryExecute("tunnel revoke 10.44.0.10", m, false, out _);
            Assert(!m.RelayEstablished && !m.TunnelTrusted && !m.Listening && m.ReceiverListening && m.PendingPackets == 0 &&
                m.Delivered.Count(p=>p==held) == 1, "Revocation removes the proxy and restores direct delivery exactly once without stopping R-01");
            DeskCommands.TryExecute("tunnel revoke 10.44.0.10", m, false, out _);
            Assert(m.Delivered.Count(p=>p==held) == 1 && !m.EstablishRelay(), "Repeated revocation cannot duplicate traffic or reopen an untrusted proxy");
            m.SetReceiverListening(false);
            TrustEndpoints(m); m.EstablishRelay(); m.SetForwarding(false); m.Advance(12);
            m.SetListening(false); m.SetReceiverListening(true);
            StationCommands.TryExecute("mitm stop", m, out _);
            Assert(m.TunnelTrusted && !m.RelayEstablished && m.PendingPackets == 0 && m.ReceiverListening,
                "Proxy teardown retains endpoint trust and releases queued traffic");
            m.Tune(RadioChannel.Logistics);
            m.SetReceiverListening(false);
            Assert(!m.TunnelTrusted && !m.EndpointTrust(RadioChannel.Logistics, "wolf") && !m.EstablishRelay(),
                "Trust on command does not grant trust on logistics, including the shared WOLF endpoint");
            TrustEndpoints(m); m.EstablishRelay(); m.SetForwarding(false); m.Advance(17);
            m.Tune(RadioChannel.Command);
            Assert(m.PendingPackets == 0 && !m.RelayEstablished && m.TunnelTrusted,
                "Retuning releases held traffic and remembers trust only for its own circuit");
            m.Advance(MissionSimulation.Deadline*24);
            Assert(!m.SetEndpointTrust("falcon", false) && !m.SetEndpointTrust("wolf", true), "Closed operation rejects endpoint mutations");
            var fresh = new MissionSimulation();
            Assert(!fresh.TunnelTrusted && fresh.Captured.Count == 0 && fresh.TunnelCaptures.Count == 0,
                "A new operation resets trust and both capture collections");
        }

        private static void CheckIndependentComputers()
        {
            var m = new MissionSimulation();
            m.PlaceComputer(); m.TogglePower();
            DeskCommands.TryExecute("net connect 10.44.0.10", m, true, out _);
            Assert(!m.ReceiverConnected && !m.Powered, "Both physical computers start offline");
            m.ToggleReceiverPower();
            DeskCommands.TryExecute("net connect 10.44.0.10", m, true, out _);
            Assert(m.ReceiverConnected && !m.Started && !m.CableConnected, "Receiver connection is independent and does not start the clock");
            DeskCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", m, true, out _);
            Assert(!m.RelayEstablished, "Passive receiver cannot insert an interference relay");
            DeskCommands.TryExecute("sniff", m, true, out _); m.Advance(14);
            Assert(m.TunnelCaptures.Count == 2 && m.Captured.Count == 0, "Receiver captures only encrypted metadata with T-02 off");
            m.TogglePower();
            DeskCommands.TryExecute("net connect 10.44.0.30", m, false, out _); TrustEndpoints(m);
            DeskCommands.TryExecute("sniff stop", m, true, out _);
            DeskCommands.TryExecute("mitm 10.44.0.30 10.44.0.20", m, false, out _);
            DeskCommands.TryExecute("mitm hold", m, false, out _); m.Advance(34);
            Assert(!m.ReceiverListening && m.ReceiverChannel == RadioChannel.Command && m.TunnelCaptures.Count == 2,
                "Receiver retains its connection and captures while power is assigned to the proxy");
            Assert(m.PendingPackets == 1 && m.Captured.Any(p=>p.RelayRecorded && !p.Forwarded), "Proxy holds its channel independently");
            m.SetListening(false); m.SetReceiverListening(true);
            var held = m.Captured.Single(p=>!p.Forwarded); m.TogglePower();
            Assert(m.ReceiverListening && m.PendingPackets == 0 && m.Delivered.Count(p=>p==held) == 1,
                "Proxy power loss releases held traffic once without stopping receiver");
            int received = m.TunnelCaptures.Count, payloads = m.Captured.Count; m.Advance(12);
            Assert(m.TunnelCaptures.Count > received && m.Captured.Count == payloads,
                "Receiver continues recording encrypted metadata after proxy power loss without exposing payloads");
            m.TogglePower();
            DeskCommands.TryExecute("net connect 10.44.0.10", m, false, out _); TrustEndpoints(m);
            m.SetReceiverListening(false);
            DeskCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", m, false, out _); m.Advance(34);
            Assert(m.Captured.Any(p=>p.Channel==RadioChannel.Command), "Proxy captures command evidence independently of receiver");
            DeskCommands.TryExecute("mitm hold", m, false, out _);
            DeskCommands.TryExecute("sniff stop", m, false, out _);
            m.SetReceiverListening(true);
            received = m.TunnelCaptures.Count; payloads = m.Captured.Count; m.Advance(14);
            Assert(m.PendingPackets > 0 && m.TunnelCaptures.Count > received && m.Captured.Count == payloads,
                "Paused proxy recording still holds delivery while R-01 records metadata only");
            m.ToggleReceiverPower();
            Assert(m.Powered && m.RelayEstablished && !m.Forwarding && !m.ReceiverListening, "Receiver power loss leaves proxy running");
            int pending = m.PendingPackets; m.Advance(40);
            Assert(m.PendingPackets > pending, "Proxy holds packets even when neither computer records them");
            m.SetForwarding(true);
            Assert(m.PendingPackets == 0 && m.Delivered.Distinct().Count() == m.Delivered.Count, "Unrecorded held traffic is released without duplicates");
            m.ToggleReceiverPower();
            DeskCommands.TryExecute("net connect 10.44.0.10", m, true, out _);
            DeskCommands.TryExecute("sniff", m, true, out _);
            DeskCommands.TryExecute("net disconnect", m, false, out _);
            Assert(m.ReceiverListening && !m.RelayEstablished, "Proxy disconnect preserves receiver subscription");
            m.Paused = true; float elapsed = m.Elapsed; m.Advance(30);
            Assert(m.Elapsed == elapsed && m.ReceiverListening, "Pausing freezes clock without clearing receiver state");
            m.Paused = false;
            var invalid = ValidReport(); invalid.Recommendation = "";
            Assert(!m.AssessReport(invalid).Accepted && m.Outcome == MissionOutcome.Active, "Preflight identifies a missing reserve order");
            Assert(m.Submit(ValidReport()).Accepted && m.ReceiverListening && !m.Listening && m.SessionNumber==2, "Successful round preserves independent recorder subscriptions");
        }

        private static void CheckStationCommands()
        {
            var mission = new MissionSimulation();
            Assert(!StationCommands.TryExecute("python3 scripts/crack.py", mission, out _), "Bash remains separate from station commands");
            StationCommands.TryExecute("net connect 10.44.0.10", mission, out _);
            Assert(!mission.CableConnected, "CLI requires powered station");
            mission.PlaceComputer();
            StationCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", mission, out _);
            Assert(!mission.RelayEstablished, "MITM requires connection");
            StationCommands.TryExecute("net scan", mission, out var scan);
            Assert(scan.Contains("FALCON") && scan.Contains("SUPPLY") && !mission.Started, "Scan discovers both conversations without starting clock");
            StationCommands.TryExecute("net connect unknown", mission, out _);
            Assert(!mission.CableConnected, "Invalid network cannot connect");
            StationCommands.TryExecute("NET CONNECT 10.44.0.10", mission, out _);
            mission.Advance(10);
            Assert(mission.CableConnected && !mission.Listening && mission.Captured.Count == 0, "Connecting is distinct from intercepting");
            StationCommands.TryExecute("mitm 10.44.0.30 10.44.0.20", mission, out _);
            Assert(!mission.RelayEstablished, "Wrong endpoint pair rejected");
            TrustEndpoints(mission);
            StationCommands.TryExecute("MITM 10.44.0.20 10.44.0.10", mission, out _);
            mission.Advance(14);
            Assert(mission.Captured.Count == 2 && mission.Captured[0].Sender.StartsWith("FALCON") &&
                mission.Captured[1].Sender.StartsWith("WOLF") && mission.Captured.All(p => p.Intercepted && p.Forwarded),
                "Relay copies and forwards both directions");
            StationCommands.TryExecute("mitm hold", mission, out _);
            mission.Advance(40);
            var held = mission.Captured.Last();
            Assert(mission.PendingPackets == 1 && !held.Forwarded && !mission.Delivered.Contains(held), "Holding prevents delivery to recipient");
            StationCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", mission, out _);
            Assert(!mission.Forwarding, "Reinserting active relay preserves hold state");
            StationCommands.TryExecute("mitm forward", mission, out _);
            Assert(mission.PendingPackets == 0 && held.Forwarded && mission.Delivered.Count(p => p == held) == 1, "Forward drains held traffic exactly once");
            StationCommands.TryExecute("mitm forward", mission, out _);
            Assert(mission.Delivered.Count(p => p == held) == 1, "Repeated forwarding does not duplicate delivery");
            StationCommands.TryExecute("sniff stop", mission, out _);
            Assert(!mission.Listening && mission.RelayEstablished, "Recording pause preserves relay");
            StationCommands.TryExecute("sniff", mission, out _);
            Assert(mission.Listening, "Recording resumes");
            StationCommands.TryExecute("net connect 10.44.0.30", mission, out _);
            Assert(!mission.RelayEstablished, "New network requires new endpoint pair");
            TrustEndpoints(mission);
            StationCommands.TryExecute("mitm 10.44.0.30 10.44.0.20", mission, out _);
            mission.Advance(25);
            Assert(mission.Captured.Last().Channel == RadioChannel.Logistics, "Logistics relay captures logistics traffic");
            StationCommands.TryExecute("net disconnect", mission, out _);
            StationCommands.TryExecute("net tune 10.44.0.10", mission, out _);
            Assert(!mission.CableConnected && !mission.RelayEstablished && mission.TunedChannel == RadioChannel.Logistics, "Disconnected tune cannot create link");
            StationCommands.TryExecute("net connect 10.44.0.10", mission, out _);
            StationCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", mission, out _);
            mission.Advance(MissionSimulation.Deadline*24);
            StationCommands.TryExecute("mitm 10.44.0.10 10.44.0.20", mission, out _);
            Assert(!mission.Listening && !mission.ConnectCable() && !mission.EstablishRelay(), "Completed mission cannot restart capture");
            var replyOnly = new MissionSimulation();
            replyOnly.PlaceComputer(); replyOnly.ConnectCable(); TrustEndpoints(replyOnly); replyOnly.EstablishRelay();
            replyOnly.SetListening(false); replyOnly.Advance(3); replyOnly.SetListening(true); replyOnly.Advance(10);
            Assert(replyOnly.Captured.Count == 1 && !replyOnly.AssessReport(ValidReport()).Accepted, "A reply alone cannot authenticate a guessed enemy order");
        }

        private static MissionSimulation ReadyMission()
        {
            var m = new MissionSimulation();
            m.PlaceComputer();
            m.ConnectCable();
            TrustEndpoints(m);
            m.EstablishRelay();
            m.Advance(3);
            return m;
        }

        public static IntelligenceReport ValidReport() => new IntelligenceReport
        {
            Plaintext = MissionSimulation.OrderText, Target = "Alder Bridge",
            EnemyAction = "Attack", Time = "0600", Recommendation = "Reinforce crossing"
        };

        private static void Assert(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("CODEBREAKER_CHECK_FAILED: " + name);
            checks++;
            Debug.Log("CHECK PASS: " + name);
        }
    }
}
