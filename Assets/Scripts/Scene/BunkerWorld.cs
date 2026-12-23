using UnityEngine;

namespace Codebreaker
{
    [ExecuteAlways]
    public sealed class BunkerWorld : MonoBehaviour
    {
        public Camera roomCamera;
        public BunkerOperator player;
        public BunkerStation[] stations;
        public SpriteRenderer[] signalLamps;
        public Transform fan;
        public Transform printerTape;
        public CodebreakerGame Game { get; set; }
        public BunkerStation Nearby { get; private set; }
        public Vector2 Spawn => new Vector2(0, -4.8f);

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (roomCamera != null)
            {
                roomCamera.orthographic = true;
                roomCamera.orthographicSize = Mathf.Max(8.35f, 12.4f / roomCamera.aspect);
            }
            if (Game == null || Game.Mission == null || player == null) return;
            Nearby = null;
            float closest = float.MaxValue;
            foreach (var station in stations)
            {
                float d = Vector2.Distance(player.transform.position, station.Approach);
                if (d <= station.reach && d < closest) { closest = d; Nearby = station; }
            }
            bool live = Game.Mission.RelayEstablished && Game.Mission.Listening;
            for (int i = 0; i < signalLamps.Length; i++)
            {
                bool lit = i == 0 ? Game.Mission.CableConnected : i == 1 ? live : Game.UncollectedPackets > 0;
                signalLamps[i].color = lit ? Color.Lerp(new Color(0.45f, 0.85f, 0.51f, 0.4f), new Color(0.95f, 0.7f, 0.3f, 0.9f),
                    Mathf.Sin(Time.time * (i == 2 ? 7 : 3) + i) * 0.5f + 0.5f) : new Color(0.22f, 0.27f, 0.2f, 0.4f);
            }
            if (fan != null) fan.localRotation = Quaternion.Euler(0, 0, -Time.time * 270);
            if (printerTape != null)
            {
                printerTape.gameObject.SetActive(Game.UncollectedPackets > 0);
                printerTape.localScale = new Vector3(0.38f, 0.25f + Mathf.Min(Game.UncollectedPackets, 5) * 0.09f + (live ? Mathf.PingPong(Time.time * 0.08f, 0.04f) : 0), 1);
            }
        }
        public BunkerStation Station(StationKind kind)
        {
            foreach (var station in stations) if (station.kind == kind) return station;
            return null;
        }
        public Vector2 CanvasPoint(Vector3 position)
        {
            Vector3 screen = roomCamera.WorldToScreenPoint(position);
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            return new Vector2((screen.x - (Screen.width - 1600 * scale) / 2) / scale,
                (Screen.height - screen.y - (Screen.height - 900 * scale) / 2) / scale);
        }
    }
}
