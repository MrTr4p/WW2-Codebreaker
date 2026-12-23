using System;

namespace Codebreaker
{
    /// <summary>Computer time spent on one player-written Python run, independent of frame rate.</summary>
    public sealed class ScriptRun
    {
        public const float Duration = 30;
        public float Elapsed { get; private set; }
        public float Remaining => Math.Max(0, Duration - Elapsed);
        public float Progress => Elapsed / Duration;
        public bool Complete => Elapsed >= Duration;
        public void Advance(float seconds)
        {
            if (seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            Elapsed = Math.Min(Duration, Elapsed + seconds);
        }
    }
}
