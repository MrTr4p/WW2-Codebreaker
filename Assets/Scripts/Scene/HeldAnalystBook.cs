using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Codebreaker
{
    /// <summary>A first-person prop: a manila case folder, loose evidence sheets and live typesetting.</summary>
    public sealed class HeldAnalystBook : MonoBehaviour
    {
        private sealed class Surface { public Rect rect; public Transform owner; public MeshCollider collider; }
        public BookPrintCanvas Print { get; private set; }
        public bool Visible => lift>.001f;
        public bool Interactive => requested && lift>.995f && !Turning;
        public bool Turning => turnStarted>=0;
        public float Lift => lift;
        public float TurnProgress => Turning?Mathf.Clamp01(turnElapsed/.72f):0;
        public static readonly Rect LeftPage=new Rect(165,123,617,643),RightPage=new Rect(802,123,612,643);
        private const float Scale=.00135f;
        private readonly List<Surface> surfaces=new List<Surface>();
        private readonly List<Object> owned=new List<Object>();
        private Transform rig,left,right,deskBook;
        private Camera view;
        private Material paper,turnPaper,metal,cover;
        private Mesh turnMesh;
        private GameObject leaf;
        private RenderTexture snapshot;
        private bool requested,forward;
        private float lift,turnStarted=-1,turnElapsed;
        public static Rect TabRect(int index) => new Rect(1414,143+index*(620f/(CipherHandbook.Methods.Length+1)),77,620f/(CipherHandbook.Methods.Length+1)-5);

        public void Initialize(Camera camera,Transform book)
        {
            view=camera;deskBook=book;Print=new BookPrintCanvas();
            rig=Group(transform,"Open intelligence case file");
            paper=new Material(Shader.Find("Codebreaker/BookPaper"));paper.mainTexture=Print.Texture;paper.SetTexture("_BackTex",Print.Texture);owned.Add(paper);
            snapshot=new RenderTexture(Print.Texture.descriptor){name="Outgoing printed leaf"};snapshot.Create();
            turnPaper=new Material(paper);turnPaper.mainTexture=snapshot;owned.Add(turnPaper);
            metal=Material("Oxidized file fasteners",new Color(.36f,.32f,.22f),.72f,.42f);
            cover=Material("Manila folder cardstock",new Color(.68f,.52f,.29f),0,.08f);
            left=Group(rig,"Left paper stack");right=Group(rig,"Right paper stack");
            BuildPage(left,LeftPage);BuildPage(right,RightPage);
            BuildCoverLabel();
            for(int i=0;i<=CipherHandbook.Methods.Length;i++)
            {
                Rect tab=TabRect(i);
                Vector3 at=PagePoint(tab.center);at.z=.009f;
                Box(right,"Manila divider tab "+i,at,new Vector3(tab.width*Scale,tab.height*Scale,.008f),cover);
                AddSurface(right,tab,"Printed section tab "+i);
            }
            AddSurface(left,new Rect(185,82,220,41),"Case identification tab");
            Box(left,"Raised filing tab",new Vector3(-.671f,.461f,.022f),new Vector3(.30f,.062f,.008f),cover);
            Box(rig,"Scored cardstock fold",new Vector3(0,0,.027f),new Vector3(.047f,.937f,.006f),cover);
            foreach(int side in new[]{-1,1})
            {
                // Flat metal prongs hold loose sheets, with no spiral or book spine.
                Box(rig,"File fastener base",new Vector3(0,side*.28f,-.006f),new Vector3(.055f,.023f,.005f),metal);
                Box(left,"Folded file prong",new Vector3(-.030f,side*.28f,-.018f),new Vector3(.060f,.009f,.005f),metal);
                Box(right,"Folded file prong",new Vector3(.030f,side*.28f,-.018f),new Vector3(.060f,.009f,.005f),metal);
            }
            PaperClip(left,new Vector3(-.827f,.438f,-.016f));
            var turnObject=new GameObject("Flexible turning leaf",typeof(MeshFilter),typeof(MeshRenderer));turnObject.transform.SetParent(rig,false);turnObject.layer=29;
            turnMesh=new Mesh{name="Curled paper geometry"};turnMesh.MarkDynamic();owned.Add(turnMesh);
            turnObject.GetComponent<MeshFilter>().sharedMesh=turnMesh;turnObject.GetComponent<MeshRenderer>().sharedMaterial=turnPaper;
            leaf=turnObject;leaf.SetActive(false);
            var light=Group(rig,"Reading spill").gameObject.AddComponent<Light>();light.type=LightType.Point;
            light.transform.localPosition=new Vector3(-.15f,.65f,-.8f);light.color=new Color(1,.94f,.83f);light.range=2.7f;light.intensity=1.1f;light.cullingMask=1<<29;light.shadows=LightShadows.None;
            rig.gameObject.SetActive(false);
        }
        private Material Material(string name,Color color,float metallic,float smooth)
        {
            var m=new Material(Shader.Find("Codebreaker/WorkshopSurface")){name=name,color=color};
            m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",smooth);m.SetFloat("_Wear",.12f);owned.Add(m);return m;
        }
        private static Transform Group(Transform parent,string name)
        {var go=new GameObject(name);go.layer=29;go.transform.SetParent(parent,false);return go.transform;}
        private GameObject Box(Transform parent,string name,Vector3 at,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.layer=29;go.transform.SetParent(parent,false);
            go.transform.localPosition=at;go.transform.localScale=size;Destroy(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;return go;
        }
        private static Vector3 PagePoint(Vector2 p)
        {
            float x=(p.x-792)*Scale,y=(444.5f-p.y)*Scale;
            float u=Mathf.Clamp01(Mathf.Abs(x)/.85f);
            return new Vector3(x,y,-Mathf.Sin(u*Mathf.PI)*.012f);
        }
        private void BuildPage(Transform parent,Rect rect)
        {
            float center=(rect.center.x-792)*Scale;
            Box(parent,"Manila folder panel",new Vector3(center,0,.026f),new Vector3(rect.width*Scale+.061f,.937f,.008f),cover);
            var edge=Material("Ivory page edges",new Color(.79f,.76f,.66f),0,.1f);
            for(int i=0;i<4;i++)Box(parent,"Loose evidence sheet",new Vector3(center+i*.0015f,-i*.0017f,.007f+i*.0035f),new Vector3(rect.width*Scale,.868f,.0015f),edge);
            AddSurface(parent,rect,"Live printed paper");
        }
        private void BuildCoverLabel()
        {
            // The outside of the folded cover uses an unused strip of the live print atlas.
            var mesh=new Mesh{name="Exterior confidential case label"};owned.Add(mesh);
            mesh.vertices=new[]{new Vector3(-.105f,.18f,.032f),new Vector3(-.765f,.18f,.032f),
                new Vector3(-.765f,.04f,.032f),new Vector3(-.105f,.04f,.032f)};
            var uv=new[]{new Vector2(850f/1600,1-8f/900),new Vector2(1400f/1600,1-8f/900),
                new Vector2(1400f/1600,1-102f/900),new Vector2(850f/1600,1-102f/900)};
            mesh.uv=uv;mesh.uv2=uv;mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();
            var label=new GameObject("Typed exterior case label",typeof(MeshFilter),typeof(MeshRenderer));
            label.layer=29;label.transform.SetParent(left,false);
            label.GetComponent<MeshFilter>().sharedMesh=mesh;label.GetComponent<MeshRenderer>().sharedMaterial=paper;
        }
        private void AddSurface(Transform parent,Rect rect,string name)
        {
            int columns=rect.width>100?32:1,rows=rect.width>100?6:1;
            var mesh=new Mesh{name=name};owned.Add(mesh);
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++)
            {
                Vector2 p=new Vector2(Mathf.Lerp(rect.x,rect.xMax,x/(float)columns),Mathf.Lerp(rect.y,rect.yMax,y/(float)rows));
                vertices.Add(PagePoint(p));uv.Add(new Vector2(p.x/1600,1-p.y/900));
            }
            for(int y=0;y<rows;y++)for(int x=0;x<columns;x++)
            {int a=y*(columns+1)+x;triangles.AddRange(new[]{a,a+1,a+columns+2,a,a+columns+2,a+columns+1});}
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetUVs(1,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));go.layer=29;go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=paper;go.GetComponent<MeshCollider>().sharedMesh=mesh;
            surfaces.Add(new Surface{owner=go.transform,rect=rect,collider=go.GetComponent<MeshCollider>()});
        }
        private void PaperClip(Transform parent,Vector3 center)
        {
            var path=new List<Vector3>();
            path.Add(new Vector3(.015f,-.061f,0));path.Add(new Vector3(.015f,.015f,0));
            for(int i=1;i<=12;i++){float a=i*Mathf.PI/12;path.Add(new Vector3(Mathf.Cos(a)*.015f,.015f+Mathf.Sin(a)*.015f,0));}
            path.Add(new Vector3(-.015f,-.066f,0));
            for(int i=1;i<=12;i++){float a=Mathf.PI+i*Mathf.PI/12;path.Add(new Vector3(Mathf.Cos(a)*.012f-.003f,-.066f+Mathf.Sin(a)*.012f,0));}
            path.Add(new Vector3(.009f,.008f,0));
            var vertices=new List<Vector3>();var triangles=new List<int>();
            const int sides=8;
            for(int i=0;i<path.Count;i++)
            {
                Vector3 tangent=(path[Mathf.Min(i+1,path.Count-1)]-path[Mathf.Max(0,i-1)]).normalized;
                Vector3 normal=new Vector3(-tangent.y,tangent.x,0);
                for(int j=0;j<sides;j++)
                {float a=j*Mathf.PI*2/sides;vertices.Add(center+path[i]+.002f*(normal*Mathf.Cos(a)+Vector3.forward*Mathf.Sin(a)));}
                if(i==0)continue;
                for(int j=0;j<sides;j++){int a=(i-1)*sides+j,b=(i-1)*sides+(j+1)%sides;triangles.AddRange(new[]{a,b,b+sides,a,b+sides,a+sides});}
            }
            MeshObject(parent,"Bent steel paperclip",vertices,triangles,metal);
        }
        private void MeshObject(Transform parent,string name,List<Vector3> vertices,List<int> triangles,Material material)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=29;go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
        public void SetOpen(bool value){requested=value;}
        public void Flip(bool next)
        {
            if(!Interactive)return;
            Graphics.Blit(Print.Texture,snapshot);forward=next;turnStarted=Time.unscaledTime;turnElapsed=0;leaf.SetActive(true);Curl(0);
        }
        public void Tick(float dt)
        {
            // Keep a slow frame from skipping the folder/leaf motion altogether; mission time remains independent.
            float motionDelta=Mathf.Min(dt,.08f);
            lift=Mathf.MoveTowards(lift,requested?1:0,motionDelta/(requested?.82f:.63f));
            if(deskBook!=null)deskBook.gameObject.SetActive(lift<.015f);
            rig.gameObject.SetActive(Visible);
            if(!Visible){turnStarted=-1;leaf.SetActive(false);return;}
            float t=Mathf.SmoothStep(0,1,lift);
            rig.localPosition=Vector3.Lerp(new Vector3(.55f,-1.42f,.76f),new Vector3(-.035f,-.06f,1.26f),t);
            rig.localRotation=Quaternion.Slerp(Quaternion.Euler(52,-35,24),Quaternion.Euler(5,-2,-1.5f),t);
            float unfold=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.96f,lift));
            left.localRotation=Quaternion.Euler(0,Mathf.Lerp(-173,-9,unfold),0);
            right.localRotation=Quaternion.Euler(0,8,0);
            if(Turning)
            {
                turnElapsed+=motionDelta;
                float phase=TurnProgress;
                Curl(Mathf.SmoothStep(0,1,phase));
                if(phase>=1){turnStarted=-1;leaf.SetActive(false);}
            }
        }
        private void Curl(float t)
        {
            const int columns=36,rows=10;var vertices=new List<Vector3>();var uv=new List<Vector2>();var back=new List<Vector2>();var triangles=new List<int>();
            Rect front=forward?RightPage:LeftPage,reverse=forward?LeftPage:RightPage;
            float angle=t*Mathf.PI,width=front.width*Scale,sign=forward?1:-1;
            for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++)
            {
                float u=x/(float)columns,v=y/(float)rows,d=.018f+u*width;
                float curl=Mathf.Sin(t*Mathf.PI)*Mathf.Sin(u*Mathf.PI)*.075f;
                vertices.Add(new Vector3(sign*Mathf.Cos(angle)*d,(.5f-v)*front.height*Scale+curl*.12f,-Mathf.Sin(angle)*d-curl-.026f));
                uv.Add(new Vector2((forward?Mathf.Lerp(front.x,front.xMax,u):Mathf.Lerp(front.xMax,front.x,u))/1600,1-Mathf.Lerp(front.y,front.yMax,v)/900));
                back.Add(new Vector2((forward?Mathf.Lerp(reverse.xMax,reverse.x,u):Mathf.Lerp(reverse.x,reverse.xMax,u))/1600,1-Mathf.Lerp(reverse.y,reverse.yMax,v)/900));
            }
            for(int y=0;y<rows;y++)for(int x=0;x<columns;x++)
            {int a=y*(columns+1)+x;triangles.AddRange(forward?new[]{a,a+1,a+columns+2,a,a+columns+2,a+columns+1}:new[]{a,a+columns+2,a+1,a,a+columns+1,a+columns+2});}
            turnMesh.Clear();turnMesh.SetVertices(vertices);turnMesh.SetUVs(0,uv);turnMesh.SetUVs(1,back);turnMesh.SetTriangles(triangles,0);turnMesh.RecalculateNormals();turnMesh.RecalculateBounds();
        }
        public bool Pointer(Vector2 screen,out Vector2 printed)
        {
            printed=new Vector2(-10000,-10000);if(!Interactive)return false;
            Physics.SyncTransforms();
            var ray=view.ScreenPointToRay(new Vector3(screen.x,Screen.height-screen.y,0));
            float nearest=float.MaxValue;bool found=false;
            foreach(var surface in surfaces)if(surface.collider.Raycast(ray,out var hit,3) && hit.distance<nearest)
            {nearest=hit.distance;printed=new Vector2(hit.textureCoord.x*1600,(1-hit.textureCoord.y)*900);found=true;}
            return found;
        }
        public Vector2 ScreenPoint(Vector2 printed)
        {
            foreach(var surface in surfaces)if(surface.rect.Contains(printed))
            {
                var point=view.WorldToScreenPoint(surface.owner.TransformPoint(PagePoint(printed)));
                return new Vector2(point.x,Screen.height-point.y);
            }
            return new Vector2(-1,-1);
        }
        private void OnDestroy()
        {
            if(deskBook!=null)deskBook.gameObject.SetActive(true);
            Print?.Dispose();if(snapshot!=null){snapshot.Release();Destroy(snapshot);}
            foreach(var item in owned)if(item!=null)Destroy(item);
        }
    }
}
