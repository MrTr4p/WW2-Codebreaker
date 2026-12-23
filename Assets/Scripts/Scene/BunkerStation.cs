using UnityEngine;

namespace Codebreaker
{
    public enum StationKind { Network, Relay, Printer, Cipher, Command }

    public sealed class BunkerStation : MonoBehaviour
    {
        public StationKind kind;
        public string displayName;
        public Vector2 approachOffset;
        public float reach = 1.65f;
        public Vector2 Approach => (Vector2)transform.position + approachOffset;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.8f, 0.7f, 0.4f, 0.6f);
            Gizmos.DrawWireSphere(Approach, reach);
            Gizmos.DrawLine(transform.position, Approach);
        }
    }
}
