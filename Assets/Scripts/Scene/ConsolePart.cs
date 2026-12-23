using UnityEngine;

namespace Codebreaker
{
    public enum ConsolePartKind { MainDisplay, Scope, Paper, ConnectKey, InterceptKey, DecryptKey, EvaluateKey, CipherDial, AudioKnob, PauseKnob, ManualKnob }

    /// <summary>A real scene sprite. The matching runtime controls follow its position and scale.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class ConsolePart : MonoBehaviour
    {
        public ConsolePartKind kind;
        [Tooltip("Coordinates in the original 1600 x 900 console artwork. Change the Transform to reposition this part.")]
        public Rect referenceRect;

        public Matrix4x4 DrawingTransform(Camera camera)
        {
            var renderer = GetComponent<SpriteRenderer>();
            if (renderer.sprite == null || camera == null) return Matrix4x4.identity;
            Bounds b = renderer.sprite.bounds;
            Vector3 origin = camera.WorldToScreenPoint(transform.TransformPoint(new Vector3(b.min.x, b.max.y, 0)));
            Vector3 right = camera.WorldToScreenPoint(transform.TransformPoint(new Vector3(b.max.x, b.max.y, 0)));
            Vector3 down = camera.WorldToScreenPoint(transform.TransformPoint(new Vector3(b.min.x, b.min.y, 0)));
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            Vector2 offset = new Vector2((Screen.width - 1600 * scale) / 2, (Screen.height - 900 * scale) / 2);
            Vector3 ToCanvas(Vector3 p) => new Vector3((p.x - offset.x) / scale, (Screen.height - p.y - offset.y) / scale, 0);
            origin = ToCanvas(origin); right = ToCanvas(right); down = ToCanvas(down);
            var m = Matrix4x4.identity;
            m.SetColumn(0, (right - origin) / referenceRect.width);
            m.SetColumn(1, (down - origin) / referenceRect.height);
            m.SetColumn(2, new Vector4(0, 0, 1, 0));
            Vector3 translation = origin - (right - origin) * (referenceRect.x / referenceRect.width) -
                (down - origin) * (referenceRect.y / referenceRect.height);
            m.SetColumn(3, new Vector4(translation.x, translation.y, 0, 1));
            return m;
        }
    }
}
