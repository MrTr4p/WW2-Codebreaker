using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private bool missionIntro, awaitingMissionOrder;
        private bool reviewingMissionResult;
        private const float SessionReportSeconds = 8;
        private float missionContinueAt;
        private SessionResult missionResult;
        private string missionStartNotice = "";
        private ReadingAssessment paperVerification;
        private string checkedReading = "";
        private int checkedPacket = -1, checkedMission = -1;

        private string SessionTimerState => Mission.Outcome != MissionOutcome.Active ? "OPERATION ENDED" :
            missionIntro ? "SESSION RESULT" : WatchingTraining ? "TRAINING / TIMER HELD" : Mission.Paused ? "SESSION PAUSED" :
            !Mission.Started ? "READY / START RECORDING" : "SESSION ACTIVE";

        private void DrawSessionTimer()
        {
            bool urgent = Mission.Started && !missionIntro && Mission.Outcome == MissionOutcome.Active &&
                Mission.SessionEndsAt - Mission.Elapsed <= 60;
            Color color = urgent ? FieldUI.Hex("FF9B80") : FieldUI.Hex("EADBAB");
            FieldUI.Fill(new Rect(450,7,660,55),new Color(.025f,.038f,.032f,.97f));
            FieldUI.Border(new Rect(450,7,660,55),new Color(color.r,color.g,color.b,.6f));
            ui.Text(new Rect(467,13,177,22),"SESSION " + (missionIntro ? missionResult.Number : Mission.SessionNumber),17,color,ui.Mono);
            ui.Text(new Rect(467,37,177,17),missionIntro ? "RESULT / TIMER HELD" : "TIME REMAINING",11,FieldUI.Paper,ui.Mono);
            ui.Text(new Rect(649,11,162,46),missionIntro ? "--:--" : Mission.Remaining,35,color,ui.Mono);
            ui.Text(new Rect(825,14,274,22),SessionTimerState,14,color,ui.Mono);
            string execution = (missionIntro ? missionResult.ExecutionTime : Mission.SessionTime).Insert(2,":");
            ui.Text(new Rect(825,37,274,18),"ORDERS EXECUTE AT " + execution,12,FieldUI.Paper,ui.Mono);
            float progress = Mathf.Clamp01((Mission.SessionEndsAt-Mission.Elapsed)/Mission.SessionDuration);
            FieldUI.Fill(new Rect(451,59,658*progress,3),color);
        }

        private static Color VerdictColor(ReadingAssessment result) => result == null ? FieldUI.Hex("8A744A") :
            result.Correct ? FieldUI.Hex("2E6D4D") : result.Verdict == ReadingVerdict.Incorrect ? FieldUI.Hex("A33F35") : FieldUI.Hex("926C2B");

        private ReadingAssessment CheckPlayerReading(Transmission packet, string reading)
        {
            checkedPacket = packet?.Id ?? -1; checkedReading = reading; checkedMission = Mission.SessionNumber;
            paperVerification = Mission.VerifyDecryption(checkedPacket, reading);
            return paperVerification;
        }

        private ReadingAssessment PaperReadingStatus(Transmission packet, string reading) =>
            checkedPacket == packet?.Id && checkedReading == reading && checkedMission == Mission.SessionNumber ? paperVerification : null;

        private void ShowMissionResult()
        {
            if (Mission.SessionHistory.Count == 0) return;
            presentedSessions = Mission.SessionHistory.Count;
            missionResult = Mission.SessionHistory[presentedSessions - 1];
            assessment = missionResult.Message;
            missionIntro = Mission.Outcome == MissionOutcome.Active;
            reviewingMissionResult = !missionIntro;
            missionContinueAt = Time.realtimeSinceStartup + SessionReportSeconds;
            Mission.Paused = false;
            missionStartNotice = "";
            try
            {
                File.WriteAllText(Path.Combine(Terminal.Workspace,"notes",
                    "mission-"+missionResult.Number.ToString("000")+"-report.txt"),missionResult.ReportText);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { missionStartNotice="Could not save this session report: "+ex.Message; }
            CloseReportDropdown();
            if (modeledRoom != null || signalsRoom != null) SetRoomFocus(RoomFocus.Report);
            else Navigate(GamePage.Command);
        }

        private bool MissionShellBusy => commandRunning || new[] { receiverDesk, transmitterDesk }.Any(d =>
            d != null && (d.Running || d.Runtime.Busy));

        private void UpdateSessionTransition()
        {
            if (missionIntro && Time.realtimeSinceStartup >= missionContinueAt && !MissionShellBusy)
                BeginNextMission();
        }

        private void DrawMissionIntroduction()
        {
            var color = missionResult.ReportAccepted ? FieldUI.Hex("2E6D4D") : FieldUI.Hex("A33F35");
            FieldUI.Fill(new Rect(316,206,960,71),new Color(color.r,color.g,color.b,.12f));
            ui.Text(new Rect(336,224,920,43),"SESSION " + missionResult.Number + " / " + missionResult.Status,26,color,ui.Mono);
            ui.Text(new Rect(336,294,905,108),missionResult.Message,21,DeskInk,ui.Serif,true);
            ui.Text(new Rect(336,405,905,78),"ENEMY ORDER: " + missionResult.Order,15,DeskInk,ui.Mono,true);
            ui.Text(new Rect(336,497,900,35),"CITIES HELD " + missionResult.FriendlyCities + "/12     STRONGHOLDS CAPTURED " +
                missionResult.CapturedStrongholds + "/4",22,DeskInk,ui.Mono);
            ui.Text(new Rect(336,554,900,66),missionIntro ?
                "The next session starts automatically. Its timer is held while you read this report." :
                Mission.Outcome != MissionOutcome.Active ? Mission.ResultTitle :
                "Saved session report. The current session timer continues while you review it.",21,DeskInk,ui.Serif,true);
            ui.Text(new Rect(336,643,900,43),missionStartNotice.Length > 0 ? missionStartNotice :
                "Filed in your session history. Reopen this report from the dispatch sheet.",17,DeskInk,ui.Serif,true);
            if (missionIntro)
            {
                string continuation = MissionShellBusy ? "Finishing computation; continuing automatically…" :
                    "Continuing automatically in " + Mathf.Max(0,Mathf.CeilToInt(missionContinueAt-Time.realtimeSinceStartup)) + "s…";
                ui.Text(new Rect(336,702,905,43),continuation,21,color,ui.Mono,true);
                FieldUI.Fill(new Rect(336,756,905*Mathf.Clamp01((missionContinueAt-Time.realtimeSinceStartup)/SessionReportSeconds),3),color);
            }
            else if (DeskPaperButton(new Rect(336,701,905,45),"Return to dispatch")) reviewingMissionResult=false;
        }

        private void BeginNextMission()
        {
            if (!missionIntro || MissionShellBusy) return;
            try
            {
                File.WriteAllText(Path.Combine(Terminal.Workspace,"field-evidence.txt"),Mission.CipherEvidence);
                File.WriteAllText(Path.Combine(Terminal.Workspace,"listening-lead.txt"),Mission.SessionBriefing);
                foreach (string name in new[] { "decrypted", "assessment" })
                {
                    string active = Path.Combine(Terminal.Workspace,"notes",name+".txt");
                    if (File.Exists(active)) File.Copy(active,Path.Combine(Terminal.Workspace,"notes",
                        "mission-"+missionResult.Number.ToString("000")+"-"+name+".txt"),true);
                }
                foreach (string name in new[] { "decrypted", "assessment" })
                    File.Delete(Path.Combine(Terminal.Workspace,"notes",name+".txt"));
                File.Delete(Path.Combine(Terminal.Workspace,"captures","selected.txt"));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                missionStartNotice="Could not archive the previous reading. Retrying automatically: "+ex.Message;
                missionContinueAt=Time.realtimeSinceStartup+3;
                return;
            }

            plaintext=assessment=roomTime=roomTarget=roomAction="";
            oracleInspectorOpen=oracleHistoryOpen=false;
            selected=null; awaitingMissionOrder=true; notebookPacket=evidenceId=-1; interceptIndex=-1;
            paperVerification=null; checkedPacket=checkedMission=-1; checkedReading=paperNotice=paperField="";
            foreach (var desk in new[] { receiverDesk,transmitterDesk })
            {
                if (desk==null) continue;
                desk.Desktop.PowerOff(); // Release the completed app, preserving physical power and scripts.
                desk.PacketIndex=-1; desk.CandidateIndex=0; desk.DesktopMenu=desk.EditingKey=false;
                desk.Verification=null;
                desk.DesktopNotice="Mission "+Mission.SessionNumber+": awaiting a new command order.";
                AddDeskOutput(desk,"\n=== MISSION "+Mission.SessionNumber+" / NEW ORDERS / "+Mission.Remaining+" ===\n"+Mission.SessionBriefing);
            }
            Mission.Paused=false;
            bool recording=false;
            if (!Mission.RequiresTrafficDiscovery && Mission.Powered &&
                Mission.EndpointTrust(Mission.SessionChannel,Mission.SessionSender.Id) && Mission.EndpointTrust(Mission.SessionChannel,Mission.SessionRecipient.Id))
            {
                Mission.SetReceiverListening(false);
                if(Mission.TunedChannel!=Mission.SessionChannel)Mission.Tune(Mission.SessionChannel);
                if(!Mission.CableConnected)Mission.ConnectCable();
                recording=Mission.RelayEstablished ? Mission.SetListening(true) : Mission.EstablishRelay();
            }
            missionIntro=reviewingMissionResult=false;
            if (recording) SetRoomFocus(RoomFocus.Intercepts);
            else if (transmitterDesk!=null && Mission.Powered)
            { transmitterDesk.Desktop.Open(DesktopApp.Bash); SetRoomFocus(RoomFocus.Transmitter); }
            else SetRoomFocus(RoomFocus.Room);
            Notify("MISSION "+Mission.SessionNumber+" STARTED. "+(recording?
                "Listening for a fresh command order.":"New listening lead: "+Mission.SessionSender.Label+". Type briefing for the capture steps."));
        }

        private void FollowCurrentMissionPacket(Transmission packet)
        {
            if (!awaitingMissionOrder || missionIntro || packet.SessionNumber!=Mission.SessionNumber || packet.Channel!=Mission.SessionChannel) return;
            bool order=Mission.IsCurrentOrder(packet);
            if (selected!=null && selected.SessionNumber==Mission.SessionNumber && !order) return;
            SelectPacket(packet); awaitingMissionOrder=!order; notebookPacket=packet.Id; evidenceId=-1;
            interceptIndex=Mission.Captured.IndexOf(packet);
            foreach (var desk in new[] { receiverDesk,transmitterDesk })
                if (desk!=null && !desk.Desktop.Locked) desk.PacketIndex=interceptIndex;
        }

        private void CheckSavedReading(DeskSession desk)
        {
            try
            {
                string reading=desk.Runtime.ReadDecryption();
                desk.Verification=Mission.VerifyCapturedReading(reading);
                desk.DesktopNotice=desk.Verification.Message;
                if (desk.Verification.Correct && desk.Verification.IsOrder)
                { plaintext=reading; SetRoomFocus(RoomFocus.Report); }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { desk.DesktopNotice=ex.Message; }
        }
    }
}
