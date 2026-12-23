using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private void DrawCommand()
        {
            ScreenHeading("04 / INTELLIGENCE ASSESSMENT", Mission.Outcome == MissionOutcome.Active ? "AWAITING YOUR WORD" : "AFTER ACTION");
            if (Mission.Outcome != MissionOutcome.Active) { DrawOutcome(); return; }
            if(missionIntro){DrawMissionIntroduction();return;}
            HandleReportDropdownPointer();
            DrawReportDropdown(0,new Rect(152,299,479,40),"DATE",roomTime,timeOptions,value=>roomTime=value,false);
            DrawReportDropdown(1,new Rect(152,390,479,40),"ACTION",roomAction,actionOptions,value=>roomAction=value,false);
            DrawReportDropdown(2,new Rect(152,481,479,40),"DESTINATION",roomTarget,targetOptions,value=>roomTarget=value,false);
            if (ScreenKey(new Rect(152,569,479,34),"SEND TO COMMAND")) SubmitRoomReport();
            ui.Text(new Rect(664,299,338,200),assessment,13,FieldUI.Amber,ui.Mono,true);
            DrawReportDropdownMenu();
        }

        private void DrawOutcome()
        {
            bool success = Mission.Outcome == MissionOutcome.Success;
            ui.Text(new Rect(152, 273, 479, 25), success ? "TRANSMISSION AUTHENTICATED" : "OPERATION COMPLETE", 13,
                success ? Phosphor : FieldUI.Red, ui.Mono);
            ui.Text(new Rect(152, 317, 479, 76), Mission.ResultTitle, 31, success ? Phosphor : FieldUI.Red, ui.Serif, true);
            ui.Text(new Rect(152, 414, 479, 129), Mission.CommanderMessage, 16, Phosphor, ui.Mono, true);
            DrawBattlefield();
            ui.Text(new Rect(664, 493, 338, 72), Mission.Sites[1].Activity + "\n" + Mission.Sites[2].Activity, 13, DimPhosphor, ui.Mono, true);
            if (ScreenKey(new Rect(152, 569, 479, 34), "BEGIN ANOTHER OPERATION")) resetOpen = true;
        }
    }
}
