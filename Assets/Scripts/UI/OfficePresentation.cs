using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private OfficeAudio officeAudio;
        private MaterialPropertyBlock officeMaterial;
        private float fanSpeed,printerLength=1;
        private readonly int[] displayedPacketCount={0,0};

        private void InitOfficePresentation()
        {
            officeAudio=modeledRoom.GetComponent<OfficeAudio>();
            officeMaterial=new MaterialPropertyBlock();fanSpeed=fanRunning?870:0;printerLength=1;
            displayedPacketCount[0]=displayedPacketCount[1]=0;
        }
        private void OfficeSfx(OfficeSound sound,Vector3 position)
        {if(!muted && officeAudio!=null)officeAudio.Play(sound,position);}
        private void UpdateOfficePresentation(float dt)
        {
            UpdateHeldNotebook(dt);
            if(notebookDirty && Time.realtimeSinceStartup>=notebookSaveAt)SaveCipherNotebook();
            if(modeledRoom.bayGuides!=null)
                for(int i=0;i<modeledRoom.bayGuides.Length;i++)
                {
                    bool carrying=carriedComputer>=0;
                    bool valid=carrying && (equipment.Occupant(i)<0||equipment.Occupant(i)==carriedComputer);
                    var guide=modeledRoom.bayGuides[i];
                    guide.enabled=carrying;
                    if(carrying)
                    {
                        bool hover=officeHover!=null&&officeHover.action==OfficeAction.Bay&&officeHover.index==i;
                        Color c=valid?new Color(.20f,.63f,.45f):new Color(.55f,.14f,.06f);
                        officeMaterial.Clear();officeMaterial.SetColor("_Color",c*.45f);
                        officeMaterial.SetColor("_EmissionColor",c*(hover?1.0f:.32f));guide.SetPropertyBlock(officeMaterial);
                        guide.widthMultiplier=hover?.022f:.012f;
                    }
                    bool matching=carriedPlug>=0 && equipment.Bay(carriedPlug)==i;
                    int occupant=equipment.Occupant(i);
                    Color lamp=matching?new Color(.55f,.88f,.70f):occupant>=0&&equipment.Powered(occupant)?new Color(.17f,.58f,.30f):occupant>=0&&equipment.Plugged(occupant)?new Color(.54f,.30f,.08f):new Color(.06f,.065f,.05f);
                    officeMaterial.Clear();officeMaterial.SetColor("_Color",lamp);
                    officeMaterial.SetColor("_EmissionColor",lamp*(matching?1.0f+.35f*Mathf.Sin(Time.unscaledTime*6):occupant>=0&&equipment.Plugged(occupant)?.6f:0));
                    modeledRoom.outletLamps[i].SetPropertyBlock(officeMaterial);
                }
            if(!Mission.Paused)
            {
                fanSpeed=Mathf.MoveTowards(fanSpeed,fanRunning?870:0,dt*430);
                if(modeledRoom.fanHead!=null && fanSpeed>1)modeledRoom.fanHead.localRotation=Quaternion.Euler(0,Mathf.Sin(Time.unscaledTime*.38f)*18,0);
                modeledRoom.fanRotor.Rotate(0,0,-dt*fanSpeed,Space.Self);
            }
            printerLength=Mathf.MoveTowards(printerLength,1+Mathf.Min(Mission.Captured.Count,6)*.09f,dt*.12f);
            modeledRoom.printerPaper.localScale=new Vector3(1,1,printerLength);
            if(modeledRoom.taskLight!=null)modeledRoom.taskLight.enabled=lampsOn;
        }
        private void DrawOfficePresentation()
        {
            if(roomFocus==RoomFocus.Cipher || roomFocus==RoomFocus.Analysis && analystDesk)return;
            float scale=Mathf.Clamp(Screen.width/1600f,.75f,1.25f);
            int small=Mathf.RoundToInt(12*scale);
            ui.Text(new Rect(28,22,330,29),"WW2 CODEBREAKER",Mathf.RoundToInt(23*scale),new Color(.76f,.73f,.59f),ui.Serif);
            ui.Text(new Rect(29,54,300,22),"SIGNALS SECTION  /  04",small,new Color(.47f,.53f,.49f),ui.Mono);
            ui.Text(new Rect(Screen.width-230,22,202,30),Mission.Clock,Mathf.RoundToInt(23*scale),FieldUI.Paper,ui.Mono,false,TextAnchor.UpperRight);
            if(roomFocus==RoomFocus.Room || roomFocus==RoomFocus.Analysis || AtComputer)
            ui.Text(new Rect(29,80,Mathf.Min(700,Screen.width-420),48),
                "CITIES "+Mission.FriendlyCities+"/12   ·   ENEMY STRONGHOLDS "+Mission.CapturedStrongholds+"/4",
                small, FieldUI.Paper,ui.Mono);
            string status=Mission.Paused?"CLOCK PAUSED":Mission.ReceiverListening?"R-01  /  LISTENING":Mission.Listening?"T-02  /  RECORDING":equipment.Powered(0)?"R-01  /  STANDBY":"R-01  /  OFFLINE";
            ui.Text(new Rect(Screen.width-380,56,352,22),status,small,Mission.ReceiverListening||Mission.Listening?new Color(.47f,.76f,.57f):FieldUI.Muted,ui.Mono,false,TextAnchor.UpperRight);
            float meterWidth=300*scale, meterX=Screen.width-28-meterWidth;
            Color powerColor=Mission.Power.Available==0?FieldUI.Amber:ReceiverGreen;
            FieldUI.Fill(new Rect(meterX-12,88,meterWidth+24,(AtComputer?58:112)*scale),new Color(.018f,.027f,.024f,.85f));
            ui.Text(new Rect(meterX,95,meterWidth,24),Mission.Power.Status,small,powerColor,ui.Mono,false,TextAnchor.UpperRight);
            float cell=(meterWidth-27)/PowerBudget.Capacity;
            for(int i=0;i<PowerBudget.Capacity;i++)
                FieldUI.Fill(new Rect(meterX+i*(cell+3),88+34*scale,cell,8*scale),i<Mission.Power.Used?powerColor:new Color(.15f,.19f,.17f));
            if(!AtComputer)
                ui.Text(new Rect(meterX,88+53*scale,meterWidth,48*scale),"R-01: "+Mission.Power.Usage(0)+"   T-02: "+Mission.Power.Usage(1)+
                    "\nListen 7 / Python 5 / PC 1",small,FieldUI.Paper,ui.Mono,false,TextAnchor.UpperRight);
            string hint=OfficeHint();
            if(roomFocus==RoomFocus.Analysis)
            {
                ui.Text(new Rect(28,Screen.height-43,Screen.width-56,24),PaperWorkbenchOpen?
                    "CLICK BLANK + TYPE  Pencil guesses    BACKSPACE  Erase    SIDE TABS  Reference    ESC  Pause / desk":
                    "← →  Turn pages    SIDE TABS  Cipher index / PAPER workbench    PgUp / PgDn  Intercepts    ESC  Pause / desk",small,FieldUI.Paper,ui.Mono);
                return;
            }
            float width=Mathf.Min(Screen.width-56,Mathf.Max(450,hint.Length*small*.59f+32));
            float height=hint.Length*small*.59f>width-32?65:46;
            var plate=new Rect(28,Screen.height-height-22,width,height);
            FieldUI.Fill(plate,new Color(.018f,.027f,.024f,.80f));
            FieldUI.Fill(new Rect(plate.x,plate.y,2,plate.height),new Color(.52f,.44f,.28f,.85f));
            ui.Text(new Rect(plate.x+14,plate.y+12,plate.width-28,plate.height-15),hint,small,FieldUI.Paper,ui.Mono,true);
            if(officeHover==null || AtComputer || roomFocus!=RoomFocus.Room)return;
            // Four quiet corner marks identify the actual raycast target, without an action button.
            var collider=officeHover.GetComponent<BoxCollider>();if(collider==null)return;
            Bounds b=collider.bounds;Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
            for(int i=0;i<8;i++)
            {
                Vector3 p=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                p=modeledRoom.view.WorldToScreenPoint(p);if(p.z<=0)return;
                Vector2 point=new Vector2(p.x,Screen.height-p.y);min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            if(max.x-min.x>Screen.width*.65f || max.y-min.y>Screen.height*.65f)return;
            Color ink=new Color(.75f,.78f,.62f,.6f);
            float length=8*scale;
            foreach(int side in new[]{0,1})foreach(int end in new[]{0,1})
            {
                float x=side==0?min.x-4:max.x+4,y=end==0?min.y-4:max.y+4;
                FieldUI.Fill(new Rect(side==0?x:x-length,y,length,1),ink);
                FieldUI.Fill(new Rect(x,end==0?y:y-length,1,length),ink);
            }
        }
    }
}
