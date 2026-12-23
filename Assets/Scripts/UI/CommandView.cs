using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private void DrawBattlefield()
        {
            Rect map = new Rect(664, 262, 338, 207);
            FieldUI.Grid(map, 18);
            ui.Text(new Rect(670, 266, 320, 22), "WESTERN SECTOR       N ^", 11, DimPhosphor, ui.Mono);
            // River and roads are phosphor traces on the situational display.
            Color river = FieldUI.Hex("396D61");
            FieldUI.Wire(new Vector2(820, 297), new Vector2(800, 348), river, 7);
            FieldUI.Wire(new Vector2(800, 348), new Vector2(827, 390), river, 7);
            FieldUI.Wire(new Vector2(827, 390), new Vector2(813, 463), river, 7);
            FieldUI.Wire(new Vector2(700, 391), new Vector2(952, 391), DimPhosphor);
            FieldUI.Wire(new Vector2(952, 391), new Vector2(918, 319), DimPhosphor);
            MapPin(701, 391, Mission.Sites[0], "HQ", false);
            MapPin(827, 391, Mission.Sites[1], "ALDER", true);
            MapPin(952, 391, Mission.Sites[2], "RIDGE", false);
            MapPin(918, 319, Mission.Sites[3], "DEPOT", false);
            MapPin(730, 309, Mission.Sites[4], "FALCON", false);
            if (Mission.Outcome == MissionOutcome.Success)
            {
                FieldUI.Wire(new Vector2(707, 381), new Vector2(819, 381), Phosphor, 3);
                ui.Text(new Rect(673, 443, 320, 20), "RESERVE -> CROSSING HOLDS", 11, Phosphor, ui.Mono);
            }
            else if (Mission.Outcome == MissionOutcome.Failure)
                ui.Text(new Rect(673, 443, 320, 20), "ENEMY CONTROLS THE CROSSING", 11, FieldUI.Red, ui.Mono);
        }
        private void MapPin(float x, float y, BattlefieldSite site, string name, bool above)
        {
            Color color = site.Owner == Allegiance.Allied ? Phosphor : site.Owner == Allegiance.Enemy ? FieldUI.Red : FieldUI.Amber;
            FieldUI.Border(new Rect(x - 5, y - 5, 10, 10), color, 2);
            ui.Text(new Rect(x - 38, above ? y - 28 : y + 14, 76, 22), name, 11, color, ui.Mono, false, TextAnchor.MiddleCenter);
            var endpoint = NetworkMap.AtSite(site.Name);
            if (endpoint != null) ui.Text(new Rect(x-48,above?y-43:y+32,96,18),endpoint.Address,10,color,ui.Mono,false,TextAnchor.MiddleCenter);
        }
    }
}
