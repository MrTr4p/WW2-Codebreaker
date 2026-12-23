using System;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        [Serializable] private sealed class MapPinProbe { public string name,owner;public float x,y; }
        private MapPinProbe[] MapProbePins()
        {
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            var result=new MapPinProbe[CityCoordinates.Length];
            for(int i=0;i<result.Length;i++)
            {
                var p=CityPoint(i);
                result[i]=new MapPinProbe{name=Mission.Sites[i].Name,owner=Mission.Sites[i].Owner.ToString(),
                    x=(Screen.width-1600*scale)/2+p.x*scale,y=(Screen.height-900*scale)/2+p.y*scale};
            }
            return result;
        }
        private int mapSite=1;
        private static readonly Rect CampaignMapBounds=new Rect(314,210,970,481);
        // Fixed geography: the river, bridge, road junctions and city pins agree.
        private static readonly Vector2[] CityCoordinates = {
            new Vector2(.13f,.54f), new Vector2(.59f,.52f), new Vector2(.77f,.51f),
            new Vector2(.75f,.20f), new Vector2(.94f,.09f), new Vector2(.91f,.77f),
            new Vector2(.10f,.18f), new Vector2(.47f,.19f), new Vector2(.47f,.76f),
            new Vector2(.10f,.88f), new Vector2(.29f,.10f), new Vector2(.30f,.66f),
            new Vector2(.29f,.91f), new Vector2(.67f,.89f), new Vector2(.30f,.36f),
            new Vector2(.47f,.39f)
        };
        private static readonly int[,] CityRoads={
            {0,14},{14,6},{6,10},{10,7},{7,15},{14,15},{15,1},{1,2},{2,3},{3,4},
            {0,11},{11,8},{8,13},{11,12},{12,9},{9,0},{8,1},{2,5},{5,13},{14,10}
        };
        private Vector2 CityPoint(int index) => new Vector2(CampaignMapBounds.x+CityCoordinates[index].x*CampaignMapBounds.width,
            CampaignMapBounds.y+CityCoordinates[index].y*CampaignMapBounds.height);
        private static Vector2 MapPoint(float x,float y) => new Vector2(CampaignMapBounds.x+x*CampaignMapBounds.width,
            CampaignMapBounds.y+y*CampaignMapBounds.height);

        private void DrawRoomMap()
        {
            PaperBase("Western sector — field map",Mission.CampaignStatus);
            Rect bounds=CampaignMapBounds;
            FieldUI.Fill(bounds,FieldUI.Hex("D6D2AF"));
            var faint=new Color(.30f,.36f,.24f,.13f);
            for(int x=0;x<=12;x++)FieldUI.Wire(MapPoint(x/12f,0),MapPoint(x/12f,1),faint,.7f);
            for(int y=0;y<=6;y++)FieldUI.Wire(MapPoint(0,y/6f),MapPoint(1,y/6f),faint,.7f);
            for(int x=0;x<12;x++)ui.Text(new Rect(bounds.x+x*bounds.width/12+5,bounds.y+3,40,18),
                ((char)('A'+x)).ToString(),10,FieldUI.Hex("85886C"),ui.Mono);

            // A coast cut into the eastern edge, with parallel water contours.
            for(float y=.38f;y<1;y+=.008f)
            {
                float shore=.985f-.045f*Mathf.Sin((y-.38f)*6)-.025f*Mathf.Sin(y*19);
                Vector2 p=MapPoint(shore,y);
                FieldUI.Fill(new Rect(p.x,p.y,bounds.xMax-p.x,4.5f),FieldUI.Hex("A6BFC0"));
            }
            for(int band=0;band<3;band++)
                MapPath(FieldUI.Hex("93AEB1"),.8f,MapPoint(.985f+band*.006f,.45f),MapPoint(.97f+band*.006f,.63f),
                    MapPoint(.98f+band*.006f,.83f),MapPoint(.97f+band*.006f,.98f));

            DrawMapWood(.18f,.29f,5,4);
            DrawMapWood(.37f,.52f,4,3);
            DrawMapWood(.69f,.66f,4,4);
            DrawMapContours(.80f,.37f,.16f,.19f);
            DrawMapContours(.86f,.08f,.14f,.13f);
            DrawMapContours(.11f,.72f,.14f,.10f);
            ui.Text(new Rect(bounds.x+30,bounds.y+142,210,30),"WESTHAVEN LOWLANDS",12,FieldUI.Hex("89916D"),ui.Serif);
            ui.Text(new Rect(bounds.x+675,bounds.y+161,200,30),"E A S T E R N  H I L L S",11,FieldUI.Hex("898265"),ui.Serif);

            Vector2[] river={MapPoint(.54f,0),MapPoint(.56f,.12f),MapPoint(.53f,.27f),MapPoint(.57f,.39f),
                MapPoint(.59f,.52f),MapPoint(.55f,.67f),MapPoint(.60f,.80f),MapPoint(.62f,.90f),MapPoint(.59f,1)};
            MapPath(FieldUI.Hex("869F9D"),19,river);
            MapPath(FieldUI.Hex("A4BCB9"),13,river);
            MapPath(new Color(.82f,.88f,.81f,.45f),1.3f,river);
            ui.Text(new Rect(bounds.x+511,bounds.y+106,125,24),"RIVER ALDER",11,FieldUI.Hex("526F72"),ui.Serif);

            // Roads are drawn beneath the settlements. Their pale center follows the ink edge.
            for(int road=0;road<CityRoads.GetLength(0);road++)
            {
                Vector2 a=CityPoint(CityRoads[road,0]),b=CityPoint(CityRoads[road,1]);
                Vector2 bend=Vector2.Lerp(a,b,.49f)+new Vector2((road%3-1)*9,(road%2==0?1:-1)*7);
                MapPath(FieldUI.Hex("9C8C65"),4.5f,a,bend,b);
                MapPath(FieldUI.Hex("ECE0B9"),2.2f,a,bend,b);
            }
            // The actual road bridge crosses the river at Alder's pin.
            Vector2 bridge=CityPoint(1);
            FieldUI.Wire(bridge+new Vector2(-22,-7),bridge+new Vector2(22,-7),FieldUI.Hex("665D49"),2);
            FieldUI.Wire(bridge+new Vector2(-22,7),bridge+new Vector2(22,7),FieldUI.Hex("665D49"),2);
            DrawMapRadioLine(CityPoint(4),CityPoint(2),FieldUI.Hex("557B69"));
            DrawMapRadioLine(CityPoint(3),CityPoint(2),FieldUI.Hex("678E99"));
            foreach (int remote in new[] {2,3,4,5}) DrawMapRadioLine(CityPoint(0),CityPoint(remote),new Color(.32f,.48f,.41f,.4f));
            DrawMapRadioLine(CityPoint(4),CityPoint(3),new Color(.32f,.48f,.41f,.4f));
            foreach (int peer in new[] {2,3,4}) DrawMapRadioLine(CityPoint(5),CityPoint(peer),new Color(.32f,.48f,.41f,.4f));

            for(int i=0;i<Mission.Sites.Count && i<CityCoordinates.Length;i++)DrawCityPin(i);
            FieldUI.Border(bounds,FieldUI.Hex("9B9576"));
            // Compass and a scale bar are cartographic marks, not UI cards.
            Vector2 north=MapPoint(.04f,.08f);
            FieldUI.Wire(north+new Vector2(0,25),north,DeskInk,1.5f);
            FieldUI.Wire(north,north+new Vector2(-5,10),DeskInk,1.5f);
            FieldUI.Wire(north,north+new Vector2(5,10),DeskInk,1.5f);
            ui.Text(new Rect(north.x-7,north.y-20,22,25),"N",13,DeskInk,ui.Mono);
            for(int tick=0;tick<5;tick++)FieldUI.Fill(new Rect(bounds.x+18+tick*18,bounds.yMax-15,18,4),tick%2==0?DeskInk:DeskPaper);
            ui.Text(new Rect(bounds.x+18,bounds.yMax-39,150,23),"0    5    10 km",10,DeskInk,ui.Mono);

            var site=Mission.Sites[Mathf.Clamp(mapSite,0,Mission.Sites.Count-1)];
            Color owner=site.Owner==Allegiance.Allied?FieldUI.Hex("35694E"):FieldUI.Hex("A14D3C");
            Disc(new Vector2(325,720),6,owner);
            ui.Text(new Rect(340,705,610,28),site.Name+" / "+(site.Owner==Allegiance.Allied?"ALLIED CONTROL":"ENEMY CONTROL"),18,owner,ui.Serif);
            ui.Text(new Rect(317,738,650,38),site.Activity,13,DeskInk,ui.Mono,true);
            ui.Text(new Rect(988,708,300,65),"Green: Allied / Red: Enemy\nSolid: roads / Dashed: radio\nClick a city pin for its status.",12,DeskInk,ui.Mono,true);
        }

        private void DrawCityPin(int index)
        {
            Vector2 point=CityPoint(index);
            var site=Mission.Sites[index];
            bool left=CityCoordinates[index].x>.86f;
            var color=site.Owner==Allegiance.Allied?FieldUI.Hex("35694E"):FieldUI.Hex("A14D3C");
            Disc(point,22,new Color(color.r,color.g,color.b,.10f));
            // Tiny building footprints make each pin a settlement on the map.
            for(int building=0;building<4;building++)
                FieldUI.Fill(new Rect(point.x-10+building%2*12,point.y+9+building/2*8,5+building%2*3,5),new Color(.34f,.31f,.23f,.45f));
            if(index==mapSite)Disc(point,12,DeskInk);
            Disc(point,8.5f,DeskPaper); Disc(point,5.5f,color);
            float labelX=left?point.x-218:point.x+14;
            float labelWidth=left?204:194;
            var align=left?TextAnchor.UpperRight:TextAnchor.UpperLeft;
            ui.Text(new Rect(labelX,point.y-24,labelWidth,27),site.Name,16,DeskInk,ui.Serif,false,align);
            var host=NetworkMap.AtSite(site.Name);
            if(host!=null)ui.Text(new Rect(labelX,point.y+13,labelWidth,24),host.Address,11,FieldUI.Hex("665E45"),ui.Mono,false,align);
            float hitWidth=Mathf.Max(ui.Style(16,DeskInk,ui.Serif).CalcSize(new GUIContent(site.Name)).x+6,host!=null?104:0);
            if(Touch(new Rect(point.x-13,point.y-14,27,30),"SELECT "+site.Name.ToUpperInvariant()) ||
                Touch(new Rect(left?point.x-14-hitWidth:labelX,point.y-24,hitWidth,host!=null?59:27),"SELECT "+site.Name.ToUpperInvariant()))mapSite=index;
        }

        private static void MapPath(Color color,float width,params Vector2[] points)
        { for(int i=1;i<points.Length;i++)FieldUI.Wire(points[i-1],points[i],color,width); }

        private void DrawMapContours(float x,float y,float radiusX,float radiusY)
        {
            for(int ring=1;ring<=5;ring++)
            {
                Vector2 previous=Vector2.zero;
                for(int step=0;step<=36;step++)
                {
                    float angle=step*Mathf.PI*2/36;
                    float wobble=1+.07f*Mathf.Sin(angle*3+ring*.8f)+.04f*Mathf.Cos(angle*7);
                    float px=x+Mathf.Cos(angle)*radiusX*ring/5*wobble,py=y+Mathf.Sin(angle)*radiusY*ring/5*wobble;
                    Vector2 current=MapPoint(Mathf.Clamp01(px),Mathf.Clamp01(py));
                    if(step>0)FieldUI.Wire(previous,current,new Color(.47f,.43f,.29f,.24f),.7f);
                    previous=current;
                }
            }
        }

        private void DrawMapWood(float x,float y,int columns,int rows)
        {
            for(int row=0;row<rows;row++)for(int column=0;column<columns;column++)
            {
                Vector2 point=MapPoint(x+column*.013f+row%2*.006f,y+row*.026f);
                var ink=new Color(.30f,.42f,.26f,.33f);
                FieldUI.Wire(point+new Vector2(-3,2),point+new Vector2(0,-4),ink,1);
                FieldUI.Wire(point+new Vector2(0,-4),point+new Vector2(3,2),ink,1);
                FieldUI.Wire(point+new Vector2(-3,2),point+new Vector2(3,2),ink,1);
                FieldUI.Wire(point+new Vector2(0,2),point+new Vector2(0,5),ink,1);
            }
        }

        private static void DrawMapRadioLine(Vector2 a,Vector2 b,Color color)
        {
            int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/11);
            for(int i=0;i<steps;i+=2)FieldUI.Wire(Vector2.Lerp(a,b,(float)i/steps),Vector2.Lerp(a,b,(float)(i+1)/steps),color,1.3f);
        }
    }
}
