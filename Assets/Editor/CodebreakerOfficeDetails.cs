using System;
using UnityEngine;

namespace Codebreaker.Editor
{
    public static partial class CodebreakerModeling
    {
        private static void BuildDetails(Transform root,ModeledOffice office)
        {
            root.gameObject.AddComponent<OfficeAudio>();
            var detail=Group(root,"Workshop details / modeled hardware and furnishing");
            var ivory=Mat("Label enamel",new Color(.69f,.67f,.53f),.05f,.25f);
            var red=Mat("Oxide paint",new Color(.30f,.085f,.045f),.12f,.25f);
            BuildAnalystBook(detail,office);
            // The window has actual louver blades, cords and a pelmet.
            Box(detail,"Window pelmet",new Vector3(-2.45f,3.07f,3.12f),new Vector3(2.38f,.14f,.25f),wood);
            for(int i=0;i<6;i++)
                Box(detail,"Blackout blind slat",new Vector3(-2.45f,2.97f-i*.11f,3.11f),new Vector3(2.10f,.084f,.035f),dark,.006f).transform.localRotation=Quaternion.Euler(-24,0,0);
            for(int i=-1;i<=1;i+=2)
                Cylinder(detail,"Blind cord",new Vector3(-2.45f+i*.86f,2.67f,3.07f),.004f,.74f,rubber,false);
            // Lower wall trim and a service cabinet fill the side views.
            foreach(int side in new[]{-1,1})
            {
                Box(detail,"Side wainscot",new Vector3(side*4.15f,.53f,.25f),new Vector3(.12f,1.06f,6.3f),green);
                Box(detail,"Side chair rail",new Vector3(side*4.05f,1.08f,.25f),new Vector3(.12f,.07f,6.3f),woodEdge);
                Box(detail,"Skirting",new Vector3(side*4.04f,.13f,.25f),new Vector3(.12f,.20f,6.3f),wood);
            }
            Box(detail,"Back skirting",new Vector3(0,.13f,3.24f),new Vector3(8.1f,.20f,.13f),wood);
            var cabinet=Group(detail,"Spare valve cabinet",new Vector3(3.80f,1.75f,1.85f));
            Box(cabinet,"Cabinet carcass",Vector3.zero,new Vector3(.65f,1.05f,.49f),green,.035f);
            for(int j=0;j<3;j++)
            {
                Box(cabinet,"Metal drawer",new Vector3(0,-.34f+j*.34f,-.26f),new Vector3(.58f,.29f,.04f),steel);
                Box(cabinet,"Pull",new Vector3(0,-.34f+j*.34f,-.30f),new Vector3(.14f,.025f,.045f),brass);
                Text(cabinet,new[]{"VALVES","FUSES","LEADS"}[j],new Vector3(0,-.26f+j*.34f,-.287f),.04f,new Color(.73f,.71f,.56f));
            }
            // A narrow shelf, binders, notices and a shaded task lamp give the room a working history.
            Box(detail,"Manual shelf",new Vector3(-3.45f,2.1f,1.45f),new Vector3(1.30f,.065f,.38f),wood);
            for(int i=0;i<7;i++)
            {
                var book=Box(detail,"Bound signal register",new Vector3(-3.94f+i*.145f,2.31f,1.48f),new Vector3(.11f,.36f+(i%3)*.025f,.25f),i%3==0?red:green);
                Box(book.transform,"Spine label",new Vector3(0,-.04f,-.13f),new Vector3(.075f,.12f,.008f),ivory,.001f);
                Text(book.transform,(i+1).ToString("00"),new Vector3(0,-.04f,-.137f),.031f,new Color(.12f,.13f,.10f));
            }
            var notices=Group(detail,"Duty notices",new Vector3(-.75f,2.40f,3.19f));
            notices.localRotation=Quaternion.Euler(0,0,-3);
            Box(notices,"Duty roster sheet",Vector3.zero,new Vector3(.42f,.50f,.009f),paper,.001f);
            Text(notices,"NIGHT WATCH\n\n0552 — 0600\n\nLISTEN. VERIFY.\nREPORT.",new Vector3(0,.015f,-.009f),.038f,new Color(.17f,.16f,.12f));
            Cylinder(notices,"Roster pin",new Vector3(0,.225f,-.02f),.012f,.022f,brass);
            // Layered desk edging, brass corner guards and screws remain separate meshes.
            for(int i=-1;i<=1;i+=2)
            {
                Box(detail,"Desktop corner protector",new Vector3(i*2.87f,.998f,.22f),new Vector3(.15f,.018f,.15f),brass,.012f);
                for(int j=0;j<2;j++)Cylinder(detail,"Corner screw",new Vector3(i*(2.84f+j*.06f),1.012f,.22f),.012f,.008f,steel,false);
            }
            // A reading lamp: foot, articulated stem, shade, lit underside and real local light.
            var lamp=Group(detail,"Anglepoise task lamp",new Vector3(-2.68f,1.04f,1.43f));
            Cylinder(lamp,"Weighted lamp foot",Vector3.zero,.17f,.055f,green,false);
            Rod(lamp,"Lower articulated arm",new Vector3(0,.04f,0),new Vector3(-.08f,.43f,.04f),.022f,brass);
            Rod(lamp,"Upper articulated arm",new Vector3(-.08f,.43f,.04f),new Vector3(.17f,.78f,-.06f),.019f,brass);
            Cylinder(lamp,"Lamp hinge",new Vector3(-.08f,.43f,.04f),.045f,.05f,rubber);
            var shade=Group(lamp,"Shade",new Vector3(.17f,.78f,-.06f));
            Cylinder(shade,"Enamel lamp shade",Vector3.zero,.20f,.12f,green,false);
            Cylinder(shade,"Ivory reflector",new Vector3(0,-.066f,0),.17f,.014f,ivory,false);
            Cylinder(shade,"Warm lamp bulb",new Vector3(0,-.079f,0),.065f,.014f,amber,false);
            Light(lamp,"Local reading light",new Vector3(.17f,.67f,-.06f),new Color(1,.68f,.35f),1.6f,2.4f);
            office.taskLight=lamp.Find("Local reading light").GetComponent<Light>();office.taskLight.shadows=LightShadows.None;
            // The printer has a side shelf, leaving the third bay's cable and outlet unobstructed.
            Box(detail,"Teleprinter side shelf",new Vector3(3.12f,.94f,1.15f),new Vector3(.77f,.15f,.84f),wood,.025f);
            Box(detail,"Shelf support",new Vector3(3.43f,.45f,1.15f),new Vector3(.055f,.90f,.055f),steel);
            // A desk blotter and real pencil near the dispatch, clear of every power bay.
            var pencil=Box(detail,"Dispatch pencil",new Vector3(.22f,1.053f,.035f),new Vector3(.012f,.012f,.25f),woodEdge,.004f);
            pencil.transform.localRotation=Quaternion.Euler(0,12,0);
            Box(pencil.transform,"Graphite tip",new Vector3(0,0,.132f),new Vector3(.005f,.005f,.02f),dark,.002f);
            // Target guides live on the desk. They illuminate only during placement.
            office.bayGuides=new LineRenderer[3];office.outletLamps=new MeshRenderer[3];
            var guideMat=Mat("Bay guide light",new Color(.1f,.3f,.25f),0,.2f,new Color(.12f,.45f,.28f));
            for(int i=0;i<3;i++)
            {
                var guide=Group(office.bays[i],"Placement guide").gameObject.AddComponent<LineRenderer>();
                guide.generateLightingData=true;guide.useWorldSpace=false;guide.positionCount=5;guide.widthMultiplier=.014f;guide.sharedMaterial=guideMat;
                guide.SetPositions(new[]{new Vector3(-.64f,.014f,-.64f),new Vector3(-.64f,.014f,.54f),new Vector3(.64f,.014f,.54f),new Vector3(.64f,.014f,-.64f),new Vector3(-.64f,.014f,-.64f)});
                guide.enabled=false;office.bayGuides[i]=guide;
                office.outletLamps[i]=Cylinder(office.outlets[i],"Socket continuity lamp",new Vector3(0,.063f,-.078f),.012f,.012f,Mat("Socket lamp "+i,Color.black,0,.3f,Color.black)).GetComponent<MeshRenderer>();
                Text(office.bays[i],"INSTALL / 0"+(i+1),new Vector3(0,.01f,-.44f),.055f,new Color(.34f,.38f,.34f)).transform.localRotation=Quaternion.Euler(90,0,0);
            }
            foreach(var pc in office.computers)DetailComputer(pc,ivory);
            // Let the entire fan head oscillate around its stand while the blades keep spinning.
            var fan=office.fanRotor.parent;
            office.fanHead=Group(fan,"Oscillating head",new Vector3(0,.49f,0));
            var moving=new System.Collections.Generic.List<Transform>();
            foreach(Transform part in fan)
                if(part!=office.fanHead && (part.name.Contains("Motor")||part.name.Contains("fan blades")||part.name.Contains("cage")||part.name.Contains("Cage")))moving.Add(part);
            foreach(var part in moving)part.SetParent(office.fanHead,true);
        }
        private static void Rod(Transform parent,string name,Vector3 from,Vector3 to,float radius,Material material)
        {
            var rod=Cylinder(parent,name,(from+to)*.5f,radius,(to-from).magnitude,material,false);
            rod.transform.localRotation=Quaternion.FromToRotation(Vector3.up,to-from);
        }
        private static void DetailComputer(ModeledComputer pc,Material ivory)
        {
            Transform body=pc.transform;
            pc.glass.sharedMaterial.shader=Shader.Find("Codebreaker/CRTGlass");
            pc.glass.sharedMaterial.SetColor("_Tint",pc.index==0?new Color(.25f,1,.46f):new Color(1,.57f,.19f));
            pc.glass.sharedMaterial.SetFloat("_Power",0);
            var badge=Box(body,"Etched identification plate",new Vector3(-.12f,.192f,-.326f),new Vector3(.58f,.072f,.012f),brass,.006f);
            Text(badge.transform,pc.index==0?"R-01  /  RECEIVER":"T-02  /  INTERFERENCE",new Vector3(0,0,-.009f),.042f,new Color(.1f,.12f,.095f));
            for(int i=-1;i<=1;i+=2)Cylinder(badge.transform,"Plate rivet",new Vector3(i*.27f,0,-.009f),.009f,.008f,steel);
            // An actual analog signal-strength meter, animated independently on each machine.
            Box(body,"Meter surround",new Vector3(.49f,.79f,-.277f),new Vector3(.135f,.105f,.035f),brass,.012f);
            Box(body,"Meter scale",new Vector3(.49f,.79f,-.299f),new Vector3(.116f,.085f,.008f),ivory,.007f);
            for(int i=-2;i<=2;i++)
            {
                float a=i*22*Mathf.Deg2Rad;
                var tick=Box(body,"Meter graduation",new Vector3(.49f+Mathf.Sin(a)*.042f,.753f+Mathf.Cos(a)*.058f,-.306f),new Vector3(.003f,.010f,.003f),dark,.001f);
                tick.transform.localRotation=Quaternion.Euler(0,0,-i*22);
            }
            pc.signalNeedle=Group(body,"Signal needle",new Vector3(.49f,.753f,-.310f));
            Box(pc.signalNeedle,"Needle",new Vector3(0,.025f,0),new Vector3(.003f,.056f,.003f),dark,.001f);
            Text(body,"SIGNAL",new Vector3(.49f,.72f,-.30f),.025f,new Color(.72f,.71f,.58f));
            // Individual keycaps move when typed; their legends are geometry-backed text.
            Transform keys=body.Find("Individually modeled keys");
            pc.keys=new Transform[keys.childCount];
            string legends="1234567890-+=QWERTYUIOP[]\\ASDFGHJKL;'  ZXCVBNM,./   ";
            for(int i=0;i<keys.childCount;i++)
            {
                pc.keys[i]=keys.GetChild(i);
                if(i<52 && i<legends.Length && legends[i]!=' ')
                {
                    var label=Text(pc.keys[i],legends[i].ToString(),new Vector3(0,.020f,0),.032f,new Color(.55f,.56f,.47f));
                    label.transform.localRotation=Quaternion.Euler(90,0,0);
                }
            }
            Hit(body.Find("Keyboard housing").gameObject,OfficeAction.Screen,pc.index,"USE KEYBOARD",new Vector3(.90f,.16f,.43f));
            Light(body,"CRT light spill",new Vector3(-.06f,.42f,-.48f),pc.index==0?new Color(.34f,1,.53f):new Color(1,.61f,.28f),0,1.15f);
            pc.screenLight=body.Find("CRT light spill").GetComponent<Light>();pc.screenLight.shadows=LightShadows.None;
            // A braided strain-relief sleeve makes the free lead easier to find.
            for(int i=0;i<4;i++)Cylinder(pc.loosePlug,"Plug strain relief",new Vector3(0,0,-.075f-i*.014f),.025f,.009f,rubber);
        }
    }
}
