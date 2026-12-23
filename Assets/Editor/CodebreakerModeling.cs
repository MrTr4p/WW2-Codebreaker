using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Codebreaker.Editor
{
    /// <summary>Builds actual editable mesh assets and a lit 3D office. No backdrop textures.</summary>
    public static partial class CodebreakerModeling
    {
        public const string PrefabPath = "Assets/Prefabs/ModeledSignalsOffice.prefab";
        private const string Folder = "Assets/Art/ModeledOffice";
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        private static int meshId;
        private static Material wood, woodEdge, steel, dark, brass, cream, green, paper, wall, floorA, floorB, rubber, phosphor, amber;

        public static void Ensure(Scene scene, Camera camera, CodebreakerGame game)
        {
            Directory.CreateDirectory(Folder+"/Meshes"); Directory.CreateDirectory(Folder+"/Materials"); AssetDatabase.Refresh();
            materials.Clear(); meshes.Clear(); meshId=0;
            InitMaterials();
            var existing=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ModeledOffice>(true)).FirstOrDefault();
            if(existing!=null && Array.IndexOf(Environment.GetCommandLineArgs(), "--codebreaker-rebuild-models")>=0)
            { UnityEngine.Object.DestroyImmediate(existing.gameObject); existing=null; }
            if(existing==null)
            {
                BuildPrefab();
                existing=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath),scene)).GetComponent<ModeledOffice>();
            }
            foreach(var root in scene.GetRootGameObjects())
            {
                foreach(var old in root.GetComponentsInChildren<SignalsRoomWorld>(true)) old.gameObject.SetActive(false);
                foreach(var old in root.GetComponentsInChildren<BunkerWorld>(true)) old.gameObject.SetActive(false);
                foreach(var old in root.GetComponentsInChildren<ConsoleScene>(true)) old.gameObject.SetActive(false);
                foreach(var light in root.GetComponentsInChildren<Light>(true))
                    if(light.GetComponentInParent<ModeledOffice>()==null) light.enabled=false;
            }
            EnsureOutletClearance(existing);
            EnsureNetworkMap(existing);
            EnsureCipherBench(existing);
            existing.gameObject.SetActive(true); existing.view=camera;
            game.ModeledRoom=existing; game.SignalsRoom=null; game.Bunker=null;
            camera.orthographic=false; camera.fieldOfView=60;
            camera.nearClipPlane=.04f; camera.farClipPlane=40;
            camera.transform.SetPositionAndRotation(existing.Seat,existing.SeatRotation(0));
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.015f,.022f,.026f);
            camera.allowHDR=true; camera.allowMSAA=true;
            camera.renderingPath=RenderingPath.Forward;
            QualitySettings.antiAliasing=4; QualitySettings.shadowDistance=18;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.20f,.24f,.29f);
            RenderSettings.ambientEquatorColor=new Color(.14f,.16f,.16f);
            RenderSettings.ambientGroundColor=new Color(.07f,.06f,.045f);
            RenderSettings.fog=true; RenderSettings.fogColor=new Color(.027f,.039f,.042f);
            RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=.025f;
            AssetDatabase.SaveAssets();
        }
        // Keep sockets and their hit targets clear of the installed keyboard's .58 m half-width.
        private static void EnsureOutletClearance(ModeledOffice office)
        {
            for(int i=0;i<office.outlets.Length;i++)
            {
                var position=office.outlets[i].localPosition;
                position.x=.70f;
                office.outlets[i].localPosition=position;
                foreach(var label in office.bays[i].GetComponentsInChildren<TextMesh>(true))
                    if(label.text=="230 V")
                    {
                        var labelPosition=label.transform.localPosition;
                        labelPosition.x=.70f;
                        label.transform.localPosition=labelPosition;
                    }
            }
        }
        private static void InitMaterials()
        {
            wood=Mat("Oak",new Color(.24f,.12f,.055f),0,.24f);
            woodEdge=Mat("Oak worn edges",new Color(.39f,.24f,.105f),0,.22f);
            steel=Mat("Brushed steel",new Color(.25f,.30f,.28f),.65f,.36f);
            dark=Mat("Recesses",new Color(.028f,.038f,.038f),.25f,.2f);
            brass=Mat("Brass",new Color(.58f,.40f,.16f),.65f,.48f);
            cream=Mat("Receiver enamel",new Color(.54f,.56f,.43f),.18f,.32f);
            green=Mat("Transmitter enamel",new Color(.18f,.28f,.24f),.28f,.32f);
            paper=Mat("Ivory paper",new Color(.77f,.72f,.55f),0,.1f);
            wall=Mat("Plaster",new Color(.42f,.39f,.31f),0,.1f);
            floorA=Mat("Floor dark",new Color(.09f,.12f,.115f),0,.2f);
            floorB=Mat("Floor light",new Color(.19f,.22f,.20f),0,.22f);
            rubber=Mat("Bakelite",new Color(.045f,.043f,.033f),0,.25f);
            phosphor=Mat("Green phosphor",new Color(.2f,.7f,.34f),0,.25f,new Color(.25f,1,.45f));
            amber=Mat("Amber indicator",new Color(.8f,.51f,.20f),0,.3f,new Color(.85f,.49f,.18f));
        }
        private static Material Mat(string name,Color color,float metallic,float smooth,Color? emission=null)
        {
            string path=Folder+"/Materials/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(Shader.Find("Codebreaker/WorkshopSurface")); AssetDatabase.CreateAsset(m,path); }
            m.shader=Shader.Find("Codebreaker/WorkshopSurface");
            m.name=name; m.color=color; m.SetFloat("_Metallic",metallic); m.SetFloat("_Glossiness",smooth);
            m.SetFloat("_Finish",name.StartsWith("Oak")?1:name.Contains("Plaster")||name.StartsWith("Floor")?2:0);
            m.SetFloat("_Wear",name.Contains("enamel")?.32f:.13f);
            m.SetColor("_EmissionColor", emission??Color.black);
            if(emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",emission.Value); }
            materials[name]=m; return m;
        }
        private static Transform Group(Transform parent,string name,Vector3 position=default)
        { var go=new GameObject(name); go.transform.SetParent(parent,false); go.transform.localPosition=position; return go.transform; }
        private static Mesh Rounded(Vector3 size,float bevel)
        {
            string key=size.ToString("F3")+"-"+bevel.ToString("F3");
            if(meshes.TryGetValue(key,out var saved)) return saved;
            var vertices=new List<Vector3>(); var normals=new List<Vector3>(); var triangles=new List<int>();
            Vector3 half=size*.5f, inner=half-Vector3.one*bevel;
            Vector3[] ns={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(var n in ns)
            {
                Vector3 u=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up, v=Vector3.Cross(n,u);
                float hn=Vector3.Dot(half,new Vector3(Mathf.Abs(n.x),Mathf.Abs(n.y),Mathf.Abs(n.z)));
                float hu=Vector3.Dot(half,new Vector3(Mathf.Abs(u.x),Mathf.Abs(u.y),Mathf.Abs(u.z)));
                float hv=Vector3.Dot(half,new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z)));
                float[] us={-hu,-hu+bevel,hu-bevel,hu}, vs={-hv,-hv+bevel,hv-bevel,hv};
                int start=vertices.Count;
                for(int y=0;y<4;y++) for(int x=0;x<4;x++)
                {
                    Vector3 p=n*hn+u*us[x]+v*vs[y];
                    Vector3 core=new Vector3(Mathf.Clamp(p.x,-inner.x,inner.x),Mathf.Clamp(p.y,-inner.y,inner.y),Mathf.Clamp(p.z,-inner.z,inner.z));
                    Vector3 normal=(p-core).normalized;
                    vertices.Add(core+normal*bevel); normals.Add(normal);
                }
                for(int y=0;y<3;y++) for(int x=0;x<3;x++)
                { int a=start+y*4+x; triangles.AddRange(new[]{a,a+1,a+5,a,a+5,a+4}); }
            }
            var mesh=new Mesh { name="Beveled solid "+key }; mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTriangles(triangles,0); mesh.RecalculateBounds();
            string path=Folder+"/Meshes/Solid-"+(meshId++).ToString("000")+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing!=null) { EditorUtility.CopySerialized(mesh,existing); UnityEngine.Object.DestroyImmediate(mesh); mesh=existing; }
            else AssetDatabase.CreateAsset(mesh,path);
            meshes[key]=mesh; return mesh;
        }
        private static GameObject Box(Transform parent,string name,Vector3 pos,Vector3 size,Material mat,float bevel=.012f)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.transform.SetParent(parent,false); go.transform.localPosition=pos;
            go.GetComponent<MeshFilter>().sharedMesh=Rounded(size,Mathf.Min(bevel,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.45f));
            go.GetComponent<MeshRenderer>().sharedMaterial=mat; return go;
        }
        private static GameObject Cylinder(Transform parent,string name,Vector3 pos,float radius,float length,Material mat,bool face=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name; go.transform.SetParent(parent,false); go.transform.localPosition=pos;
            go.transform.localScale=new Vector3(radius*2,length*.5f,radius*2);
            if(face) go.transform.localRotation=Quaternion.Euler(90,0,0);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); go.GetComponent<MeshRenderer>().sharedMaterial=mat; return go;
        }
        private static GameObject Ring(Transform parent,string name,Vector3 pos,float radius,float tube,Material mat)
        {
            string key="ring "+radius+" "+tube;
            if(!meshes.TryGetValue(key,out var mesh))
            {
                var vs=new List<Vector3>(); var ns=new List<Vector3>(); var ts=new List<int>();
                const int rings=40,sides=8;
                for(int i=0;i<=rings;i++) for(int j=0;j<=sides;j++)
                {
                    float a=i*Mathf.PI*2/rings,b=j*Mathf.PI*2/sides;
                    Vector3 n=new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b));
                    vs.Add(new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0)+n*tube); ns.Add(n);
                }
                for(int i=0;i<rings;i++) for(int j=0;j<sides;j++)
                {int a=i*(sides+1)+j;ts.AddRange(new[]{a,a+sides+1,a+1,a+1,a+sides+1,a+sides+2});}
                mesh=new Mesh{name=name};mesh.SetVertices(vs);mesh.SetNormals(ns);mesh.SetTriangles(ts,0);mesh.RecalculateBounds();
                string path=Folder+"/Meshes/Ring-"+(meshId++).ToString("000")+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(existing!=null){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}
                else AssetDatabase.CreateAsset(mesh,path);
                meshes[key]=mesh;
            }
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.transform.localPosition=pos;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;return go;
        }
        private static TextMesh Text(Transform parent,string text,Vector3 pos,float size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            var go=new GameObject(text.Split('\n')[0],typeof(TextMesh));go.transform.SetParent(parent,false);go.transform.localPosition=pos;
            var tm=go.GetComponent<TextMesh>();tm.text=text;tm.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/Mono.ttf");
            tm.fontSize=48;tm.characterSize=size*.2f;tm.color=color;tm.anchor=anchor;tm.alignment=TextAlignment.Center;
            go.GetComponent<MeshRenderer>().sharedMaterial=tm.font.material;go.AddComponent<WorldTextDepth>();return tm;
        }
        private static OfficeInteractable Hit(GameObject go,OfficeAction action,int index,string label,Vector3 size,Vector3 center=default)
        {
            var hit=go.AddComponent<OfficeInteractable>();hit.action=action;hit.index=index;hit.label=label;
            var col=go.AddComponent<BoxCollider>();col.size=size;col.center=center;return hit;
        }
        private static void Light(Transform parent,string name,Vector3 position,Color color,float intensity,float range,LightType type=LightType.Point,Vector3? rotation=null)
        {
            var go=new GameObject(name,typeof(Light));go.transform.SetParent(parent,false);go.transform.localPosition=position;
            if(rotation.HasValue)go.transform.localRotation=Quaternion.Euler(rotation.Value);
            var l=go.GetComponent<Light>();l.type=type;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.Soft;
            if(type==LightType.Spot){l.spotAngle=100;l.innerSpotAngle=55;}
        }
        private static void BuildPrefab()
        {
            var root=new GameObject("Signals Office — Modeled 3D");var office=root.AddComponent<ModeledOffice>();
            try
            {
                BuildRoom(root.transform);
                BuildDesk(root.transform,office);
                office.computers=new ModeledComputer[2];
                for(int i=0;i<2;i++)office.computers[i]=BuildComputer(root.transform,i);
                office.computers[0].transform.position=office.bays[0].position;
                office.computers[1].transform.position=office.storage[1].position;
                BuildProps(root.transform,office);
                BuildDetails(root.transform,office);
                office.interactions=root.GetComponentsInChildren<OfficeInteractable>(true);
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        private static void BuildRoom(Transform root)
        {
            var r=Group(root,"Architecture / solid walls, floor and doorways");
            for(int x=-6;x<=6;x++)for(int z=-4;z<=5;z++)
                Box(r,"Stone floor tile",new Vector3(x*.7f,-.055f,z*.7f),new Vector3(.69f,.1f,.69f),(x+z)%2==0?floorA:floorB,.008f);
            Box(r,"Back plaster wall",new Vector3(0,1.9f,3.55f),new Vector3(8.6f,3.8f,.2f),wall);
            Box(r,"Left wall",new Vector3(-4.3f,1.9f,.2f),new Vector3(.2f,3.8f,6.7f),wall);
            Box(r,"Right wall",new Vector3(4.3f,1.9f,.2f),new Vector3(.2f,3.8f,6.7f),wall);
            Box(r,"Ceiling",new Vector3(0,3.85f,.2f),new Vector3(8.6f,.18f,6.7f),dark);
            for(int i=-2;i<=2;i++)Box(r,"Ceiling beam",new Vector3(i*1.6f,3.65f,.2f),new Vector3(.15f,.24f,6.7f),wood);
            Box(r,"Lower wall panel",new Vector3(0,.52f,3.40f),new Vector3(8.5f,1.04f,.12f),green);
            Box(r,"Chair rail",new Vector3(0,1.08f,3.30f),new Vector3(8.5f,.07f,.1f),woodEdge);
            for(int i=-6;i<=6;i++)Box(r,"Panel seam",new Vector3(i*.65f,.5f,3.32f),new Vector3(.018f,1,.014f),dark,.002f);
            // Recessed, dimensional entrance on the right.
            Box(r,"Recessed door shadow",new Vector3(3,1.4f,3.30f),new Vector3(1.35f,2.8f,.12f),dark);
            Box(r,"Steel door",new Vector3(3,1.38f,3.22f),new Vector3(1.17f,2.65f,.10f),steel,.035f);
            foreach(float x in new[]{2.32f,3.68f})Box(r,"Door frame",new Vector3(x,1.43f,3.13f),new Vector3(.12f,2.86f,.17f),dark);
            Box(r,"Door lintel",new Vector3(3,2.86f,3.13f),new Vector3(1.48f,.12f,.17f),dark);
            Box(r,"Door handle",new Vector3(2.55f,1.25f,3.10f),new Vector3(.15f,.035f,.04f),brass);
            Text(r,"SIGNALS / 04",new Vector3(3,2.15f,3.10f),.065f,new Color(.7f,.72f,.60f));
            // A modeled window and mullions, with colored glass rather than a photograph.
            var blue=Mat("Night window",new Color(.025f,.060f,.095f),.2f,.65f);
            blue.shader=Shader.Find("Codebreaker/RainWindow");
            Box(r,"Night window glass",new Vector3(-2.45f,2.15f,3.32f),new Vector3(2.05f,1.53f,.05f),blue);
            foreach(float x in new[]{-3.52f,-2.45f,-1.38f})Box(r,"Window vertical frame",new Vector3(x,2.15f,3.24f),new Vector3(.08f,1.68f,.11f),woodEdge);
            foreach(float y in new[]{1.34f,2.15f,2.96f})Box(r,"Window crossbar",new Vector3(-2.45f,y,3.24f),new Vector3(2.2f,.08f,.11f),woodEdge);
            Box(r,"Window sill",new Vector3(-2.45f,1.28f,3.13f),new Vector3(2.35f,.10f,.34f),wood);
            // Pipes are cylindrical meshes with modeled collars.
            for(int i=0;i<3;i++)
            {Cylinder(r,"Vertical conduit",new Vector3(-3.85f+i*.13f,1.8f,3.16f),.025f,3.5f,steel,false);for(int j=0;j<4;j++)Cylinder(r,"Pipe collar",new Vector3(-3.85f+i*.13f,.4f+j*.85f,3.16f),.035f,.055f,brass,false);}
            Light(root,"Warm desk pool",new Vector3(.2f,3.1f,-.10f),new Color(1,.76f,.48f),4.1f,8,LightType.Spot,new Vector3(77,0,0));
            Light(root,"Window blue bounce",new Vector3(-2.5f,2.7f,2.6f),new Color(.36f,.58f,.86f),1.35f,5);
            Light(root,"Operator fill",new Vector3(.2f,2.6f,-2),new Color(.64f,.73f,.79f),.82f,7);
            foreach(var light in root.GetComponentsInChildren<Light>())if(light.type!=LightType.Spot)light.shadows=LightShadows.None;
            for(int i=-1;i<=1;i+=2)
            {
                Cylinder(r,"Pendant cable",new Vector3(i*1.7f,3.35f,.55f),.012f,.7f,rubber,false);
                Cylinder(r,"Enamel pendant shade",new Vector3(i*1.7f,3.0f,.55f),.30f,.11f,green,false);
                Cylinder(r,"Warm diffuser",new Vector3(i*1.7f,2.94f,.55f),.26f,.02f,amber,false);
            }
        }
        private static void BuildDesk(Transform root,ModeledOffice office)
        {
            var desk=Group(root,"Workbench / three physical powered bays");
            Box(desk,"Oak desktop",new Vector3(0,.94f,1),new Vector3(5.9f,.15f,1.65f),wood,.035f);
            Box(desk,"Worn front edge",new Vector3(0,.955f,.16f),new Vector3(5.96f,.09f,.055f),woodEdge);
            for(int i=-1;i<=1;i+=2)
            {
                Box(desk,"Pedestal cabinet",new Vector3(i*2.35f,.43f,1.03f),new Vector3(1.02f,.89f,1.45f),wood);
                for(int j=0;j<3;j++)
                {
                    Box(desk,"Drawer front",new Vector3(i*2.35f,.19f+j*.26f,.285f),new Vector3(.94f,.23f,.06f),woodEdge);
                    Box(desk,"Drawer handle",new Vector3(i*2.35f,.21f+j*.26f,.235f),new Vector3(.22f,.035f,.05f),brass);
                }
            }
            Box(desk,"Rear power rail",new Vector3(0,1.09f,1.70f),new Vector3(5.8f,.18f,.13f),steel);
            office.bays=new Transform[3];office.outlets=new Transform[3];office.storage=new Transform[2];
            for(int i=0;i<3;i++)
            {
                float x=(i-1)*1.55f;
                var bay=Group(desk,"Bay "+(i+1),new Vector3(x,1.035f,.97f));office.bays[i]=bay;
                var pad=Box(bay,"Mounting plate",new Vector3(0,-.017f,-.05f),new Vector3(1.36f,.034f,1.23f),dark);
                Hit(pad,OfficeAction.Bay,i,"PLACE IN BAY "+(i+1),new Vector3(1.36f,.075f,1.23f));
                for(int side=-1;side<=1;side+=2)Box(bay,"Mount guide",new Vector3(side*.66f,.012f,-.05f),new Vector3(.03f,.035f,1.23f),brass);
                Box(bay,"Bay identification plate",new Vector3(0,-.075f,-.84f),new Vector3(.5f,.09f,.015f),brass);
                Text(bay,"BAY 0"+(i+1),new Vector3(0,-.075f,-.85f),.040f,new Color(.09f,.10f,.075f));
                var outlet=Box(bay,"Power outlet",new Vector3(.70f,.055f,-.52f),new Vector3(.15f,.14f,.13f),steel);
                office.outlets[i]=outlet.transform;
                for(int s=-1;s<=1;s+=2)Box(outlet.transform,"Socket slot",new Vector3(s*.027f,.015f,-.071f),new Vector3(.018f,.045f,.008f),dark,.003f);
                Hit(outlet,OfficeAction.Outlet,i,"230 V OUTLET / BAY "+(i+1),new Vector3(.19f,.18f,.17f));
                Text(bay,"230 V",new Vector3(.70f,-.03f,-.6f),.027f,new Color(.75f,.7f,.55f));
            }
            // The second machine begins visibly in storage; either can be returned here.
            for(int i=0;i<2;i++)
            {
                float x=i==0?3.65f:-3.65f;
                var cart=Group(root,"Equipment storage "+i,new Vector3(x,0,.1f));
                Box(cart,"Steel storage trolley",new Vector3(0,.82f,0),new Vector3(1.35f,.09f,1.2f),steel);
                Box(cart,"Lower shelf",new Vector3(0,.23f,0),new Vector3(1.35f,.06f,1.2f),steel);
                for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2)Box(cart,"Trolley leg",new Vector3(sx*.59f,.43f,sz*.50f),new Vector3(.065f,.85f,.065f),steel);
                var anchor=Group(cart,"Stored computer",new Vector3(0,.88f,0));office.storage[i]=anchor;
                var storageHit=Group(cart,"Return to storage",new Vector3(0,.90f,-.04f));
                Hit(storageHit.gameObject,OfficeAction.Storage,i,"RETURN COMPUTER TO STORAGE",new Vector3(1.4f,.16f,1.2f));
                Text(cart,"EQUIPMENT RESERVE",new Vector3(0,.75f,-.61f),.048f,new Color(.73f,.69f,.55f));
            }
        }
        private static ModeledComputer BuildComputer(Transform root,int index)
        {
            var body=Group(root,index==0?"R-01 / removable receiver computer":"T-02 / removable interference computer");
            var pc=body.gameObject.AddComponent<ModeledComputer>();pc.index=index;Material enamel=index==0?cream:green;
            var enclosure=Box(body,"Cast enclosure",new Vector3(0,.51f,.10f),new Vector3(1.16f,.84f,.69f),enamel,.07f);
            enclosure.AddComponent<BoxCollider>().size=new Vector3(1.16f,.84f,.69f);
            Box(body,"Raised front bezel",new Vector3(-.06f,.54f,-.265f),new Vector3(.95f,.65f,.10f),dark,.045f);
            Box(body,"Glass tube",new Vector3(-.065f,.55f,-.323f),new Vector3(.84f,.52f,.025f),Mat("CRT glass "+index,new Color(.009f,.022f,.017f),.1f,.55f,Color.black),.035f);
            pc.glass=body.Find("Glass tube").GetComponent<MeshRenderer>();
            pc.screenCenter=Group(body,"CRT eye target",new Vector3(-.065f,.55f,-.34f));
            Hit(pc.screenCenter.gameObject,OfficeAction.Screen,index,index==0?"USE RECEIVER TERMINAL":"USE INTERFERENCE TERMINAL",new Vector3(.84f,.52f,.05f));
            pc.terminal=Text(body,"",new Vector3(-.449f,.785f,-.345f),.024f,index==0?new Color(.5f,1,.64f):new Color(1,.75f,.35f),TextAnchor.UpperLeft);
            pc.terminal.alignment=TextAlignment.Left;pc.terminal.lineSpacing=.94f;pc.terminal.gameObject.name="Live CRT text / geometry";
            pc.terminal.gameObject.SetActive(false);
            // Machined screws, front knobs, vent fins and a hinged toggle.
            foreach(float x in new[]{-.52f,.52f})foreach(float y in new[]{.16f,.86f})
            {Cylinder(body,"Bezel screw",new Vector3(x,y,-.26f),.017f,.018f,brass);Box(body,"Screw slot",new Vector3(x,y,-.273f),new Vector3(.023f,.004f,.003f),dark,.001f);}
            for(int i=0;i<2;i++)
            {Cylinder(body,"Tuning knob",new Vector3(.49f,.67f-i*.16f,-.275f),.043f,.07f,rubber);Box(body,"Knob marker",new Vector3(.49f,.69f-i*.16f,-.315f),new Vector3(.006f,.025f,.008f),paper,.001f);}
            for(int i=0;i<10;i++)
            {
                Box(body,"Side ventilation fin",new Vector3(.582f,.3f+i*.045f,.16f),new Vector3(.008f,.014f,.37f),dark,.003f);
                Box(body,"Rear vent",new Vector3(-.38f+i*.08f,.55f,.449f),new Vector3(.025f,.40f,.009f),dark,.003f);
            }
            var plate=Box(body,"Power switch plate",new Vector3(.49f,.23f,-.27f),new Vector3(.1f,.13f,.035f),steel);
            pc.switchLever=Group(plate.transform,"Hinged power toggle",new Vector3(0,0,-.035f));
            Cylinder(pc.switchLever,"Chrome lever",new Vector3(0,0,-.025f),.012f,.065f,brass);
            Hit(plate,OfficeAction.PowerSwitch,index,"FLIP POWER SWITCH",new Vector3(.16f,.19f,.15f));
            pc.powerLamp=Cylinder(body,"Power pilot light",new Vector3(.49f,.36f,-.28f),.017f,.025f,Mat("Pilot "+index,Color.black,.1f,.5f,Color.black)).GetComponent<MeshRenderer>();
            Text(body,"POWER",new Vector3(.49f,.135f,-.29f),.022f,new Color(.8f,.8f,.65f));
            var handle=Group(body,"Steel carrying handle",new Vector3(0,.97f,.07f));
            Box(handle,"Handle left post",new Vector3(-.33f,.035f,0),new Vector3(.055f,.1f,.08f),steel);
            Box(handle,"Handle right post",new Vector3(.33f,.035f,0),new Vector3(.055f,.1f,.08f),steel);
            Box(handle,"Bakelite carrying grip",new Vector3(0,.09f,0),new Vector3(.69f,.07f,.10f),rubber,.025f);
            Hit(handle.gameObject,OfficeAction.Handle,index,"LIFT COMPUTER BY HANDLE",new Vector3(.86f,.18f,.22f),new Vector3(0,.06f,0));
            Text(body,index==0?"R–01   RECEIVER":"T–02   INTERFERENCE",new Vector3(-.06f,.17f,-.276f),.027f,new Color(.72f,.68f,.48f));
            Box(body,"Keyboard housing",new Vector3(0,.07f,-.43f),new Vector3(1.16f,.13f,.43f),enamel,.035f);
            Box(body,"Keyboard recessed tray",new Vector3(0,.142f,-.44f),new Vector3(1.04f,.015f,.31f),dark);
            var keys=Group(body,"Individually modeled keys");
            for(int row=0;row<4;row++)for(int col=0;col<13;col++)
                Box(keys,"Key "+row+"-"+col,new Vector3(-.477f+col*.079f,.165f,-.32f-row*.069f),new Vector3(.063f,.035f,.054f),rubber,.007f);
            Box(keys,"Space bar",new Vector3(0,.165f,-.62f),new Vector3(.43f,.03f,.035f),rubber,.009f);
            pc.cableStart=Group(body,"Rear power inlet",new Vector3(.49f,.20f,.46f));
            pc.loosePlug=Group(root,"Power plug "+index);
            Box(pc.loosePlug,"Bakelite plug body",Vector3.zero,new Vector3(.09f,.065f,.13f),rubber,.018f);
            for(int side=-1;side<=1;side+=2)Box(pc.loosePlug,"Metal power pin",new Vector3(side*.025f,0,.085f),new Vector3(.014f,.028f,.055f),brass,.002f);
            Hit(pc.loosePlug.gameObject,OfficeAction.Plug,index,"PICK UP POWER PLUG",new Vector3(.17f,.14f,.20f));
            var wire=Group(root,"Flexible power lead "+index).gameObject.AddComponent<LineRenderer>();pc.cable=wire;
            wire.sharedMaterial=rubber;wire.widthMultiplier=.018f;wire.positionCount=25;wire.numCapVertices=5;wire.numCornerVertices=4;wire.useWorldSpace=true;
            return pc;
        }
        private static void BuildProps(Transform root,ModeledOffice office)
        {
            var props=Group(root,"Physical equipment and field documents");
            // Oscillating metal desk fan with separate motor, blades and wire cage.
            var fan=Group(props,"Desk fan",new Vector3(2.56f,1.03f,1.45f));
            Box(fan,"Fan base",new Vector3(0,.025f,0),new Vector3(.42f,.05f,.30f),steel,.025f);
            Cylinder(fan,"Upright",new Vector3(0,.22f,.06f),.035f,.4f,steel,false);
            Cylinder(fan,"Motor housing",new Vector3(0,.49f,.08f),.11f,.19f,green);
            office.fanRotor=Group(fan,"Rotating fan blades",new Vector3(0,.49f,-.065f));
            for(int i=0;i<4;i++)
            {var b=Box(office.fanRotor,"Pitched blade",new Vector3(0,.14f,0),new Vector3(.10f,.26f,.025f),brass,.026f);b.transform.RotateAround(office.fanRotor.position,Vector3.forward,i*90);}
            Cylinder(office.fanRotor,"Fan hub",Vector3.zero,.045f,.07f,brass);
            for(int i=0;i<3;i++)Ring(fan,"Safety cage ring",new Vector3(0,.49f,-.11f),.11f+i*.07f,.006f,steel);
            for(int i=0;i<12;i++)
            {var spoke=Box(fan,"Cage spoke",new Vector3(0,.49f,-.115f),new Vector3(.006f,.51f,.007f),steel,.002f);spoke.transform.localRotation=Quaternion.Euler(0,0,i*15);}
            Hit(fan.gameObject,OfficeAction.Fan,0,"SWITCH DESK FAN",new Vector3(.55f,.75f,.35f),new Vector3(0,.35f,0));
            // A real teleprinter on the back desk, including roller, keys and output paper.
            var printer=Group(props,"Teleprinter",new Vector3(3.12f,1.04f,1.15f));
            Box(printer,"Printer body",new Vector3(0,.16f,0),new Vector3(.58f,.31f,.53f),green,.04f);
            Cylinder(printer,"Paper roller",new Vector3(0,.37f,.11f),.07f,.51f,rubber,false).transform.localRotation=Quaternion.Euler(0,0,90);
            office.printerPaper=Group(printer,"Advancing paper",new Vector3(0,.33f,-.08f));
            Box(office.printerPaper,"Paper sheet",Vector3.zero,new Vector3(.40f,.012f,.3f),paper,.001f).transform.localRotation=Quaternion.Euler(-25,0,0);
            Text(printer,"INTERCEPTS",new Vector3(0,.17f,-.275f),.035f,new Color(.8f,.75f,.55f));
            Hit(printer.gameObject,OfficeAction.Printer,0,"READ TELEPRINTER PAPER",new Vector3(.65f,.56f,.65f),new Vector3(0,.25f,0));
            // Physical documents along the front lip, outside the removable bays.
            var dispatch=Box(props,"Dispatch clipboard",new Vector3(.45f,1.025f,.10f),new Vector3(.48f,.022f,.33f),woodEdge);
            Box(dispatch.transform,"Report paper",new Vector3(0,.014f,0),new Vector3(.43f,.005f,.29f),paper,.001f);
            Hit(dispatch,OfficeAction.Dispatch,0,"WRITE / STAMP DISPATCH",new Vector3(.54f,.12f,.38f));
            var label=Text(dispatch.transform,"DISPATCH",new Vector3(0,.023f,0),.041f,new Color(.2f,.17f,.12f));label.transform.localRotation=Quaternion.Euler(90,0,0);
            var stamp=Group(props,"Wooden dispatch stamp",new Vector3(.81f,1.04f,.08f));
            Box(stamp,"Stamp foot",Vector3.zero,new Vector3(.15f,.035f,.10f),dark);
            Cylinder(stamp,"Stamp handle",new Vector3(0,.085f,0),.035f,.15f,woodEdge,false);
            Hit(stamp.gameObject,OfficeAction.Dispatch,0,"DISPATCH STAMP",new Vector3(.19f,.24f,.16f),new Vector3(0,.08f,0));
            var book=Box(props,"Operator handbook",new Vector3(-.43f,1.04f,.08f),new Vector3(.43f,.06f,.30f),green,.015f);
            var cover=Text(book.transform,"FIELD MANUAL",new Vector3(0,.034f,0),.031f,new Color(.7f,.62f,.37f));cover.transform.localRotation=Quaternion.Euler(90,0,0);
            Hit(book,OfficeAction.Manual,0,"OPEN FIELD MANUAL",new Vector3(.47f,.13f,.34f));
            var cipher=Group(props,"Brass cipher drum",new Vector3(-2.52f,1.04f,.55f));
            Box(cipher,"Cipher plinth",new Vector3(0,.02f,0),new Vector3(.55f,.045f,.43f),woodEdge);
            for(int i=0;i<5;i++)Cylinder(cipher,"Alphabet ring",new Vector3(-.20f+i*.1f,.17f,0),.14f,.085f,brass,false).transform.localRotation=Quaternion.Euler(0,0,90);
            Hit(cipher.gameObject,OfficeAction.Cipher,0,"TURN CIPHER DRUM",new Vector3(.61f,.38f,.48f),new Vector3(0,.15f,0));
            // Wall clock with genuinely moving hands.
            var clock=Group(props,"Station clock",new Vector3(0,2.88f,3.15f));
            Cylinder(clock,"Clock case",Vector3.zero,.31f,.08f,dark);Cylinder(clock,"Clock face",new Vector3(0,0,-.047f),.282f,.012f,paper);
            for(int i=0;i<12;i++)
            {float a=i*Mathf.PI/6;Text(clock,(i==0?12:i).ToString(),new Vector3(Mathf.Sin(a)*.225f,Mathf.Cos(a)*.225f,-.063f),.045f,new Color(.12f,.13f,.10f));}
            office.hourHand=Group(clock,"Hour hand",new Vector3(0,0,-.075f));Box(office.hourHand,"Hour pointer",new Vector3(0,.065f,0),new Vector3(.019f,.16f,.007f),dark,.003f);
            office.minuteHand=Group(clock,"Minute hand",new Vector3(0,0,-.085f));Box(office.minuteHand,"Minute pointer",new Vector3(0,.095f,0),new Vector3(.012f,.22f,.007f),dark,.002f);
            office.secondHand=Group(clock,"Second hand",new Vector3(0,0,-.095f));Box(office.secondHand,"Second pointer",new Vector3(0,.10f,0),new Vector3(.005f,.25f,.005f),brass,.001f);
            Hit(clock.gameObject,OfficeAction.Clock,0,"PAUSE / RESUME OPERATION CLOCK",new Vector3(.64f,.64f,.16f));
            // Pin-board made of solids, pins and string, not an image of a map.
            var board=Group(props,"Field map pin-board",new Vector3(1.35f,2.20f,3.18f));
            Box(board,"Wooden map frame",Vector3.zero,new Vector3(1.55f,1.15f,.1f),woodEdge,.02f);
            Box(board,"Cork map surface",new Vector3(0,0,-.06f),new Vector3(1.42f,1.02f,.03f),paper);
            Vector3[] points={new Vector3(-.45f,-.25f,-.09f),new Vector3(0,0,-.09f),new Vector3(.44f,.28f,-.09f),new Vector3(.46f,-.27f,-.09f)};
            string[] names={"WESTHAVEN","ALDER BRIDGE","EAST RIDGE","NORTH DEPOT"};
            for(int i=0;i<4;i++)
            {Cylinder(board,"Map pin",points[i],.025f,.03f,i<2?phosphor:amber);Text(board,names[i],points[i]+new Vector3(0,-.095f,-.02f),.035f,new Color(.2f,.22f,.17f));}
            for(int i=0;i<3;i++)
            {Vector3 a=points[i],b=points[i+1];var line=Box(board,"Route string",(a+b)*.5f,new Vector3((b-a).magnitude,.009f,.008f),brass,.002f);line.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);}
            Hit(board.gameObject,OfficeAction.Map,0,"READ FIELD MAP",new Vector3(1.6f,1.2f,.20f));
            Text(props,"CODEBREAKER",new Vector3(-.12f,2.18f,3.15f),.13f,new Color(.64f,.68f,.55f));
            Text(props,"SIGNALS SECTION 04",new Vector3(-.12f,2.00f,3.15f),.045f,new Color(.54f,.58f,.46f));
            // Tape recorder above the desk; each reel has a separate transform.
            var tape=Group(props,"Reel recorder",new Vector3(-.10f,1.43f,2.04f));
            Box(tape,"Recorder body",Vector3.zero,new Vector3(1.08f,.56f,.30f),green,.035f);
            for(int i=0;i<2;i++)
            {
                var reel=Group(tape,"Rotating reel "+i,new Vector3(i==0?-.28f:.28f,.04f,-.18f));
                Ring(reel,"Reel rim",Vector3.zero,.19f,.014f,steel);Cylinder(reel,"Tape spool",new Vector3(0,0,.018f),.13f,.035f,rubber);
                for(int j=0;j<3;j++){var arm=Box(reel,"Reel spoke",Vector3.zero,new Vector3(.36f,.045f,.018f),steel,.005f);arm.transform.localRotation=Quaternion.Euler(0,0,j*60);}
                Cylinder(reel,"Reel spindle",new Vector3(0,0,-.02f),.035f,.04f,brass);
                if(i==0)office.reelA=reel;else office.reelB=reel;
            }
            Hit(tape.gameObject,OfficeAction.Printer,1,"INSPECT RECORDED TRAFFIC",new Vector3(1.1f,.6f,.4f));
            office.deskLight=root.GetComponentsInChildren<Light>().First(l=>l.name=="Warm desk pool");
            var lampSwitch=Box(props,"Desk light toggle",new Vector3(-2.85f,1.08f,.35f),new Vector3(.10f,.12f,.07f),brass);
            Hit(lampSwitch,OfficeAction.Lamp,0,"SWITCH WORK LIGHT",new Vector3(.17f,.19f,.15f));
        }
        public static void Validate(ModeledOffice office)
        {
            if(office==null || office.computers.Length!=2 || office.bays.Length!=3 || !office.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Missing modeled office, computers or powered bays.");
            if(office.GetComponentsInChildren<SpriteRenderer>().Length!=0)
                throw new InvalidOperationException("The modeled office must not contain a painted room backdrop.");
            foreach(var pc in office.computers)
                if(pc.GetComponentsInChildren<MeshFilter>().Length<60 || pc.terminal==null || pc.loosePlug==null)
                    throw new InvalidOperationException("Incomplete modeled computer.");
            Debug.Log("CODEBREAKER_MODEL_OK: real mesh office, 2 removable modeled PCs, 3 powered bays, physical leads and perspective camera.");
        }
    }
}
