using UnityEngine;
namespace Codebreaker
{
    /// <summary>Text painted on 3D equipment must respect geometry depth.</summary>
    [RequireComponent(typeof(TextMesh))]
    public sealed class WorldTextDepth : MonoBehaviour
    {
        private static Material sharedFontMaterial;
        private TextMesh label;
        private void OnEnable()
        {
            label=GetComponent<TextMesh>();
            if(sharedFontMaterial==null) sharedFontMaterial=new Material(Shader.Find("Codebreaker/WorldText"));
            sharedFontMaterial.mainTexture=label.font.material.mainTexture;
            GetComponent<MeshRenderer>().sharedMaterial=sharedFontMaterial;
            Font.textureRebuilt+=Refresh;
        }
        private void Refresh(Font font)
        { if(label!=null && font==label.font && sharedFontMaterial!=null)sharedFontMaterial.mainTexture=font.material.mainTexture; }
        private void OnDisable(){Font.textureRebuilt-=Refresh;}
    }
}
