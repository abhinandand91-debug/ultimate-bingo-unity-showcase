using System;
namespace Bingo.Core
{
    /// <summary>Countdown for the live ball. Driven by explicit Tick(dt) so it's deterministic and testable.</summary>
    public sealed class CallTimer
    {
        public float Duration { get; }
        public float Remaining { get; private set; }
        public float Normalized => Duration <= 0f ? 0f : Remaining / Duration;

        public CallTimer(float duration)
        {
            if (duration <= 0f) throw new ArgumentOutOfRangeException(nameof(duration));
            Duration = duration;
            Remaining = duration;
        }

        public void Reset() => Remaining = Duration;

        /// <returns>True when the timer ran out during this tick.</returns>
        public bool Tick(float deltaTime)
        {
            Remaining -= deltaTime;
            if (Remaining > 0f) return false;
            Remaining = 0f;
            return true;
        }
    }
}
