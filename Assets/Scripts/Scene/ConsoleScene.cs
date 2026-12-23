using System.Collections.Generic;
using UnityEngine;

namespace Codebreaker
{
    /// <summary>Saved scene hardware shared by edit mode and the running game.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ConsoleScene : MonoBehaviour
    {
        [SerializeField] private Camera displayCamera;
        private readonly Dictionary<ConsolePartKind, ConsolePart> parts = new Dictionary<ConsolePartKind, ConsolePart>();
        public Camera DisplayCamera { get => displayCamera; set => displayCamera = value; }
        private void OnEnable() { CacheParts(); FrameCamera(); }
        private void OnTransformChildrenChanged() { CacheParts(); }
        private void Update() { FrameCamera(); }
        public void CacheParts()
        {
            parts.Clear();
            foreach (var part in GetComponentsInChildren<ConsolePart>(true)) parts[part.kind] = part;
        }
        public ConsolePart Part(ConsolePartKind kind)
        {
            if (parts.Count == 0) CacheParts();
            return parts.TryGetValue(kind, out var part) ? part : null;
        }
        private void FrameCamera()
        {
            // Editor camera framing is serialized by the scene builder; only game-window
            // aspect changes are applied here, without dirtying the saved scene in edit mode.
            if (!Application.isPlaying) return;
            if (displayCamera == null) displayCamera = Camera.main;
            if (displayCamera == null) return;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float target = 1600f / 900f;
            displayCamera.orthographic = true;
            displayCamera.orthographicSize = aspect >= target ? 4.5f : 8f / aspect;
        }
    }
}
