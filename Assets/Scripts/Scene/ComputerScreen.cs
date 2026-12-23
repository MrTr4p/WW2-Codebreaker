using UnityEngine;
using UnityEngine.Rendering;

namespace Codebreaker
{
    /// <summary>A live desktop attached to the physical CRT, with matching paper-space input.</summary>
    public sealed class ComputerScreen : MonoBehaviour
    {
        public BookPrintCanvas Canvas { get; private set; }
        private GameObject surface;
        private Material material;
        private Mesh mesh;
        private const float Width = .79f, Height = .47f;
        public void Initialize(int index)
        {
            Canvas = new BookPrintCanvas(index + 1);
            surface = new GameObject("Live workstation desktop", typeof(MeshFilter), typeof(MeshRenderer));
            surface.transform.SetParent(transform, false); surface.transform.localPosition = new Vector3(0,0,-.008f);
            mesh = new Mesh { name = "CRT desktop surface" };
            mesh.vertices = new[] { new Vector3(-Width/2,Height/2,0),new Vector3(Width/2,Height/2,0),new Vector3(Width/2,-Height/2,0),new Vector3(-Width/2,-Height/2,0) };
            mesh.uv = new[] { Vector2.up,Vector2.one,Vector2.right,Vector2.zero };
            mesh.triangles = new[] { 0,1,2,0,2,3 }; mesh.RecalculateBounds();
            surface.GetComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(Shader.Find("Codebreaker/DesktopScreen")); material.mainTexture = Canvas.Texture;
            var renderer = surface.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }
        public void SetPowered(bool power) { surface.SetActive(power); }
        public bool Point(Ray ray, out Vector2 point)
        {
            point = Vector2.zero;
            if (!surface.activeSelf) return false;
            var plane = new Plane(surface.transform.forward, surface.transform.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            Vector3 local = surface.transform.InverseTransformPoint(ray.GetPoint(distance));
            point = new Vector2((local.x / Width + .5f) * 1600, (.5f - local.y / Height) * 900);
            return new Rect(0,0,1600,900).Contains(point);
        }
        public Vector2 ScreenPoint(Camera camera, Vector2 point)
        {
            var world = surface.transform.TransformPoint(new Vector3((point.x/1600-.5f)*Width,(.5f-point.y/900)*Height,0));
            Vector3 screen = camera.WorldToScreenPoint(world);
            return new Vector2(screen.x, Screen.height-screen.y);
        }
        private void OnDestroy()
        { Canvas?.Dispose(); if(material!=null)Destroy(material); if(mesh!=null)Destroy(mesh); }
    }
}
