using System;
using System.IO;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        // Opt-in, read-only telemetry for the external keyboard/mouse regression test.
        // No scene mutation or command injection is exposed by this probe.
        private bool inputProbe;
        private float nextProbe;
        [Serializable] private sealed class BunkerInputState
        {
            public float x, y, frequency;
            public bool stationOpen, patchOpen, calibrated, dispatchReady, canWalk, connected, relay;
            public int collected, captured, lead0, lead1, lead2;
            public string nearby, station, outcome;
        }
        private void WriteInputProbe()
        {
            if (!inputProbe || bunker == null || Time.realtimeSinceStartup < nextProbe) return;
            nextProbe = Time.realtimeSinceStartup + 0.1f;
            var p = bunker.player.transform.position;
            var state = new BunkerInputState
            {
                x = p.x, y = p.y, frequency = frequency, stationOpen = stationOpen, patchOpen = patchOpen,
                calibrated = calibrated, dispatchReady = dispatchReady, canWalk = CanWalkBunker,
                connected = Mission.CableConnected, relay = Mission.RelayEstablished,
                collected = collectedPackets, captured = Mission.Captured.Count,
                lead0 = sockets[0], lead1 = sockets[1], lead2 = sockets[2],
                nearby = bunker.Nearby == null ? "" : bunker.Nearby.kind.ToString(),
                station = activeStation.ToString(), outcome = Mission.Outcome.ToString()
            };
            File.WriteAllText(Path.Combine(Terminal.Workspace, "input-state.json"), JsonUtility.ToJson(state));
        }
    }
}
