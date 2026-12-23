using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private bool clockPausedBeforeMenu, audioPausedBeforeMenu, quitConfirmation, escapeHeld;
        private float pauseStartedAt, timeScaleBeforeMenu;
        private TrainingFilm pausedTraining;

        private void HandlePauseMenuKeys()
        {
            var e = Event.current;
            if (e.type == EventType.KeyUp && e.keyCode == KeyCode.Escape) escapeHeld = false;
            if (e.type != EventType.KeyDown || e.keyCode != KeyCode.Escape) return;
            if (escapeHeld) { e.Use(); return; }
            escapeHeld = true;
            if (menuOpen && quitConfirmation) quitConfirmation = false;
            else if (menuOpen) ResumeGame();
            else PauseGame();
            e.Use();
        }

        private void PauseGame()
        {
            if (menuOpen || Mission == null) return;
            clockPausedBeforeMenu = Mission.Paused;
            audioPausedBeforeMenu = AudioListener.pause;
            timeScaleBeforeMenu = Time.timeScale;
            pauseStartedAt = Time.realtimeSinceStartup;
            pausedTraining = trainingOwner?.Training;
            if (pausedTraining != null && !pausedTraining.PlaybackRequested) pausedTraining = null;
            pausedTraining?.Pause();
            Mission.Paused = true;
            menuOpen = true;
            quitConfirmation = false;
            markingPaper = false;
            Time.timeScale = 0;
            AudioListener.pause = true;
            GUIUtility.hotControl = 0;
            GUI.FocusControl(null);
        }

        private void ResumeGame()
        {
            if (!menuOpen) return;
            float heldFor = Time.realtimeSinceStartup - pauseStartedAt;
            // These deadlines use real time, unlike the mission and job clocks.
            foreach (var desk in new[] { receiverDesk, transmitterDesk })
                if (desk != null && desk.BootUntil > 0) desk.BootUntil += heldFor;
            if (missionIntro) missionContinueAt += heldFor;
            if (toastUntil > pauseStartedAt) toastUntil += heldFor;
            pageChanged += heldFor;
            Mission.Paused = clockPausedBeforeMenu;
            Time.timeScale = timeScaleBeforeMenu;
            AudioListener.pause = audioPausedBeforeMenu;
            menuOpen = quitConfirmation = false;
            pausedTraining?.Toggle();
            pausedTraining = null;
        }

        private void ReturnToDeskFromPause()
        {
            ResumeGame();
            if (modeledRoom != null || signalsRoom != null)
            {
                trainingExpanded = false;
                benchEvidenceOpen = benchOperationsOpen = oracleInspectorOpen = oracleHistoryOpen = false;
                CloseReportDropdown();
                CancelOfficeCarry();
                SetRoomFocus(RoomFocus.Room);
                // Restore the clock immediately when leaving a training film.
                EndTrainingFilm();
            }
            else
            {
                briefingOpen = resetOpen = scriptOpen = false;
                if (bunker != null) CloseStation();
            }
        }

        private void DrawPauseMenu()
        {
            FieldUI.Fill(new Rect(0, 0, 1600, 900), new Color(.008f, .016f, .012f, .82f));
            var panel = new Rect(480, 178, 640, 544);
            FieldUI.Fill(panel, FieldUI.Ink);
            FieldUI.Border(panel, FieldUI.Line, 2);
            FieldUI.Fill(new Rect(480, 178, 640, 4), FieldUI.Amber);
            ui.Text(new Rect(528, 213, 544, 23), "SIGNALS SECTION / 04", 13, FieldUI.Amber, ui.Mono);
            ui.Text(new Rect(528, 253, 544, 55), quitConfirmation ? "Leave the operation?" : "Game paused", 40, FieldUI.Paper, ui.Serif);
            ui.Text(new Rect(528, 321, 544, 49), quitConfirmation ?
                "Current mission progress will be lost. Workspace files stay on disk." :
                "SESSION " + Mission.SessionNumber + "  /  " + Mission.Remaining + " REMAINING\nMission time and computer timers are held.",
                14, FieldUI.Muted, ui.Mono, true);

            if (quitConfirmation)
            {
                if (ui.Button(new Rect(528, 403, 544, 52), "KEEP PLAYING", true)) quitConfirmation = false;
                if (ui.Button(new Rect(528, 535, 544, 52), "QUIT TO DESKTOP"))
                {
                    SaveCipherNotebook();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
            }
            else
            {
                if (ui.Button(new Rect(528, 390, 544, 52), "RESUME GAME", true)) ResumeGame();
                if (ui.Button(new Rect(528, 456, 544, 52), "RETURN TO DESK")) ReturnToDeskFromPause();
                if (ui.Button(new Rect(528, 522, 544, 52), muted ? "SOUND: OFF" : "SOUND: ON")) muted = !muted;
                if (ui.Button(new Rect(528, 588, 544, 52), "QUIT TO DESKTOP")) quitConfirmation = true;
            }
            ui.Text(new Rect(528, 665, 544, 22), quitConfirmation ? "ESC  /  Cancel" : "ESC  /  Resume game", 12, FieldUI.Muted, ui.Mono, false, TextAnchor.MiddleCenter);
        }
    }
}
