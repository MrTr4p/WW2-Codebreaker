using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Codebreaker
{
    /// <summary>Typesets live game data onto a render texture. No photographed or imported book pages.</summary>
    public sealed class BookPrintCanvas : System.IDisposable
    {
        private sealed class Item
        {
            public GameObject go;
            public Mesh mesh;
            public MeshRenderer renderer;
            public TextGenerator generator;
            public string text;
            public Font font;
            public Rect rect;
            public int size;
            public Color color;
            public bool wrap;
            public TextAnchor anchor;
            public int atlas=-1,kind;
            public Vector2 a,b;
            public float width;
            public Texture image;
            public Material imageMaterial;
            public Rect imageUV;
            public long imageFrame;
        }
        private readonly Transform root;
        private readonly Camera camera;
        private readonly List<Item> items=new List<Item>();
        private readonly Dictionary<Font,Material> fontMaterials=new Dictionary<Font,Material>();
        private readonly Material ink;
        private int used,previousUsed,atlasVersion;
        private bool dirty=true;
        public RenderTexture Texture { get; private set; }
        public BookPrintCanvas(int surfaceIndex=0)
        {
            root=new GameObject("Live surface typesetter "+surfaceIndex).transform;root.position=new Vector3(0,-2000-surfaceIndex*2000,0);
            var go=new GameObject("Book print camera");go.transform.SetParent(root,false);
            go.transform.localPosition=new Vector3(800,450,-100);
            camera=go.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=450;camera.aspect=1600f/900;
            camera.nearClipPlane=.1f;camera.farClipPlane=150;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.89f,.89f,.83f);camera.cullingMask=1<<30;camera.enabled=false;
            camera.allowHDR=false;camera.allowMSAA=false;
            Texture=new RenderTexture(2400,1350,16,RenderTextureFormat.ARGB32){name="Printed cipher pages / live",filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true,anisoLevel=4};
            Texture.Create();camera.targetTexture=Texture;
            ink=new Material(Shader.Find("Codebreaker/WorldText"));ink.mainTexture=Texture2D.whiteTexture;
            Font.textureRebuilt+=AtlasRebuilt;
        }
        private void AtlasRebuilt(Font font){atlasVersion++;dirty=true;}
        public void Begin(){used=0;}
        private Item Next()
        {
            if(used==items.Count)
            {
                var go=new GameObject("Printed mark",typeof(MeshFilter),typeof(MeshRenderer));go.layer=30;go.transform.SetParent(root,false);
                var item=new Item{go=go,mesh=new Mesh(),renderer=go.GetComponent<MeshRenderer>(),generator=new TextGenerator()};
                item.mesh.MarkDynamic();go.GetComponent<MeshFilter>().sharedMesh=item.mesh;
                item.renderer.shadowCastingMode=ShadowCastingMode.Off;item.renderer.receiveShadows=false;
                // A pooled mark always has the same print order and depth.
                // Reassigning these every frame dirties otherwise static renderers.
                go.transform.localPosition=new Vector3(0,0,-(items.Count+1)*.02f);
                item.renderer.sortingOrder=items.Count+1;items.Add(item);
            }
            var result=items[used++];if(!result.go.activeSelf)result.go.SetActive(true);return result;
        }
        public void Fill(Rect rect,Color color)
        {
            var item=Next();bool changed=item.kind!=1||item.rect!=rect||item.color!=color;
            item.kind=1;item.rect=rect;item.color=color;item.text=null;item.renderer.sharedMaterial=ink;
            if(!changed)return;dirty=true;
            Quad(item.mesh,new[]{new Vector3(rect.x,900-rect.y,0),new Vector3(rect.xMax,900-rect.y,0),new Vector3(rect.xMax,900-rect.yMax,0),new Vector3(rect.x,900-rect.yMax,0)},color);
        }
        public void Wire(Vector2 a,Vector2 b,Color color,float width)
        {
            var item=Next();bool changed=item.kind!=2||item.a!=a||item.b!=b||item.color!=color||item.width!=width;
            item.kind=2;item.a=a;item.b=b;item.color=color;item.width=width;item.text=null;item.renderer.sharedMaterial=ink;
            if(!changed)return;dirty=true;
            Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
            Vector2[] points={a+n,b+n,b-n,a-n};var vertices=new Vector3[4];
            for(int i=0;i<4;i++)vertices[i]=new Vector3(points[i].x,900-points[i].y,0);
            Quad(item.mesh,vertices,color);
        }
        public void Image(Rect rect,Texture texture,Rect? source=null,long frame=-1)
        {
            Rect uv=source??new Rect(0,0,1,1);
            var item=Next();bool changed=item.kind!=4||item.rect!=rect||item.image!=texture||item.imageUV!=uv;
            dirty|=changed||item.imageFrame!=frame||texture is RenderTexture && frame<0;
            item.kind=4;item.rect=rect;item.image=texture;item.imageUV=uv;item.imageFrame=frame;item.text=null;
            if(item.imageMaterial==null)item.imageMaterial=new Material(Shader.Find("Codebreaker/PrintedImage"));
            item.imageMaterial.mainTexture=texture;item.renderer.sharedMaterial=item.imageMaterial;
            if(!changed)return;
            Quad(item.mesh,new[]{new Vector3(rect.x,900-rect.y,0),new Vector3(rect.xMax,900-rect.y,0),new Vector3(rect.xMax,900-rect.yMax,0),new Vector3(rect.x,900-rect.yMax,0)},Color.white);
            item.mesh.uv=new[]{new Vector2(uv.x,uv.yMax),new Vector2(uv.xMax,uv.yMax),new Vector2(uv.xMax,uv.y),new Vector2(uv.x,uv.y)};
        }
        private static void Quad(Mesh mesh,Vector3[] vertices,Color color)
        {
            mesh.Clear();mesh.vertices=vertices;mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            mesh.colors=new[]{color,color,color,color};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();
        }
        public void Text(Rect rect,string text,int size,Color color,Font font,bool wrap,TextAnchor anchor)
        {
            var item=Next();bool changed=item.kind!=3||item.rect!=rect||item.text!=text||item.size!=size||item.color!=color||item.font!=font||item.wrap!=wrap||item.anchor!=anchor;
            item.kind=3;item.rect=rect;item.text=text??"";item.size=size;item.color=color;item.font=font;item.wrap=wrap;item.anchor=anchor;
            if(!fontMaterials.TryGetValue(font,out var material))
            {material=new Material(Shader.Find("Codebreaker/WorldText"));fontMaterials.Add(font,material);}
            item.renderer.sharedMaterial=material;
            if(changed || item.atlas!=atlasVersion){Typeset(item);item.atlas=atlasVersion;dirty=true;}
        }
        private static void Typeset(Item item)
        {
            // Populate otherwise reuses cached UVs after the dynamic font atlas moves.
            item.generator.Invalidate();
            var settings=new TextGenerationSettings{font=item.font,fontSize=item.size,fontStyle=FontStyle.Normal,
                color=item.color,lineSpacing=1,richText=false,scaleFactor=1,pivot=new Vector2(0,1),
                textAnchor=item.anchor,generationExtents=new Vector2(item.rect.width,item.rect.height),
                horizontalOverflow=item.wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow,
                verticalOverflow=VerticalWrapMode.Truncate,resizeTextForBestFit=false,updateBounds=true};
            item.generator.Populate(item.text,settings);
            var source=item.generator.verts;int count=source.Count/4*4;
            var vertices=new Vector3[count];var uv=new Vector2[count];var colors=new Color32[count];var triangles=new int[count/4*6];
            for(int i=0;i<count;i++)
            {
                vertices[i]=source[i].position+new Vector3(item.rect.x,900-item.rect.y,0);
                uv[i]=source[i].uv0;colors[i]=source[i].color;
            }
            for(int i=0;i<count/4;i++)
            {int v=i*4,t=i*6;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;}
            item.mesh.Clear();item.mesh.vertices=vertices;item.mesh.uv=uv;item.mesh.colors32=colors;item.mesh.triangles=triangles;item.mesh.RecalculateBounds();
        }
        public void End()
        {
            dirty|=previousUsed!=used;previousUsed=used;
            for(int i=used;i<items.Count;i++)items[i].go.SetActive(false);
            if(!dirty)return;
            // New glyph sizes can grow a dynamic font atlas. Regenerate UVs before rendering it.
            for(int pass=0;pass<3;pass++)
            {
                int version=atlasVersion;
                for(int i=0;i<used;i++)if(items[i].text!=null)
                    items[i].font.RequestCharactersInTexture(items[i].text,items[i].size,FontStyle.Normal);
                for(int i=0;i<used;i++)if(items[i].text!=null && items[i].atlas!=atlasVersion){Typeset(items[i]);items[i].atlas=atlasVersion;}
                if(version==atlasVersion)break;
            }
            foreach(var entry in fontMaterials)entry.Value.mainTexture=entry.Key.material.mainTexture;
            dirty=false;camera.Render();
        }
        public void Dispose()
        {
            Font.textureRebuilt-=AtlasRebuilt;
            foreach(var item in items){Object.Destroy(item.mesh);if(item.imageMaterial!=null)Object.Destroy(item.imageMaterial);((System.IDisposable)item.generator).Dispose();}
            foreach(var material in fontMaterials.Values)Object.Destroy(material);
            Object.Destroy(ink);
            if(Texture!=null){Texture.Release();Object.Destroy(Texture);}
            // Unity can destroy the canvas root before the screen's OnDestroy runs.
            if(root!=null)Object.Destroy(root.gameObject);
        }
    }
}
