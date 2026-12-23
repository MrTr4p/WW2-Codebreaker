using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Codebreaker.Editor
{
    public static partial class CodebreakerModeling
    {
        private static void EnsureCipherBench(ModeledOffice office)
        {
            var prefab=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if(UpdateCipherBench(prefab.GetComponent<ModeledOffice>()))PrefabUtility.SaveAsPrefabAsset(prefab,PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            UpdateCipherBench(office);
        }
        private static GameObject KitBlock(Transform parent,string name,Vector3 position,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.transform.localScale=size;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;
            return go;
        }
        private static bool UpdateCipherBench(ModeledOffice office)
        {
            var target=office.Find(OfficeAction.Cipher);
            if(target==null || target.transform.Find("Reusable analysis instruments")!=null)return false;
            foreach(var child in target.transform.Cast<Transform>().ToArray())
                if(child.name=="Alphabet ring" || child.name=="Cipher plinth")child.gameObject.SetActive(false);
            target.name="Cipher analysis kit";target.label="OPEN ANALYSIS KIT / ALPHABET STRIPS, PERIOD GRID, COLUMN TILES";
            var collider=target.GetComponent<BoxCollider>();collider.size=new Vector3(.77f,.27f,.52f);collider.center=new Vector3(0,.07f,0);
            var kit=Group(target.transform,"Reusable analysis instruments");
            KitBlock(kit,"Oak instrument tray",new Vector3(0,.025f,0),new Vector3(.72f,.045f,.46f),woodEdge);
            KitBlock(kit,"Green felt lining",new Vector3(0,.051f,0),new Vector3(.68f,.009f,.42f),green);
            foreach(int side in new[]{-1,1})
            {
                KitBlock(kit,"Tray side",new Vector3(side*.35f,.075f,0),new Vector3(.018f,.065f,.46f),woodEdge);
                KitBlock(kit,"Tray lip",new Vector3(0,.075f,side*.22f),new Vector3(.72f,.065f,.018f),woodEdge);
            }
            for(int row=0;row<2;row++)
            {
                KitBlock(kit,"Sliding alphabet strip",new Vector3(-.12f,.064f,-.105f+row*.057f),new Vector3(.42f,.012f,.046f),paper);
                Text(kit,"A B C D E F G H I J K L M",new Vector3(-.12f,.072f,-.105f+row*.057f),.013f,new Color(.16f,.18f,.14f)).transform.localRotation=Quaternion.Euler(90,0,0);
            }
            KitBlock(kit,"Period grid card",new Vector3(-.12f,.064f,.10f),new Vector3(.41f,.010f,.17f),paper);
            Text(kit,"1   2   3   4\nA   B   C   D\nE   F   G   H",new Vector3(-.12f,.071f,.10f),.027f,new Color(.18f,.22f,.19f)).transform.localRotation=Quaternion.Euler(90,0,0);
            for(int col=0;col<4;col++)
            {
                KitBlock(kit,"Movable column tile "+(col+1),new Vector3(.135f+col*.049f,.067f,.015f),new Vector3(.042f,.018f,.31f),paper);
                Text(kit,(col+1)+"\n\nA\nB\nC",new Vector3(.135f+col*.049f,.078f,.015f),.025f,new Color(.19f,.23f,.18f)).transform.localRotation=Quaternion.Euler(90,0,0);
            }
            Text(kit,"CIPHER ANALYSIS",new Vector3(0,.064f,-.233f),.035f,new Color(.75f,.69f,.49f));
            return true;
        }
    }
}
