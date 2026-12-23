using UnityEngine;

namespace Codebreaker
{
    /// <summary>Saved eye-level 2D room. The live hardware shares this artwork's coordinates.</summary>
    [ExecuteAlways]
    public sealed class SignalsRoomWorld : MonoBehaviour
    {
        public Texture2D artwork;
        public Camera roomCamera;
        public static readonly Rect ReceiverGlass = new Rect(337, 344, 255, 151);
        public static readonly Rect TransmitterGlass = new Rect(1018, 344, 250, 151);
        public static readonly Vector2 ReceiverSwitch = new Vector2(636, 483);
        public static readonly Vector2 TransmitterSwitch = new Vector2(1308, 483);

        private void LateUpdate()
        {
            if (roomCamera != null)
                roomCamera.orthographicSize = Mathf.Max(4.5f, 8f / roomCamera.aspect);
        }
    }
}
