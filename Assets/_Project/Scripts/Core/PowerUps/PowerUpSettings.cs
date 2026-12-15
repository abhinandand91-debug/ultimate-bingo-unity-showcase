using System;

namespace Bingo.Core
{
    /// <summary>Tuning for one power-up slot. Serializable so GameConfig can embed it.</summary>
    [Serializable]
    public sealed class PowerUpSettings
    {
        public PowerUpId id;
        public float cooldownSeconds = 20f;
        public int usesPerGame = 3;
        public float durationSeconds;
        public int magnitude;

        public static PowerUpSettings[] Defaults() => new[]
        {
            new PowerUpSettings { id = PowerUpId.AutoMark, cooldownSeconds = 20f, usesPerGame = 3 },
            new PowerUpSettings { id = PowerUpId.Multiplier, cooldownSeconds = 25f, usesPerGame = 2, durationSeconds = 8f, magnitude = 4 },
            new PowerUpSettings { id = PowerUpId.Compass, cooldownSeconds = 15f, usesPerGame = 3, durationSeconds = 2.5f },
            new PowerUpSettings { id = PowerUpId.Freeze, cooldownSeconds = 30f, usesPerGame = 2, durationSeconds = 5f },
            new PowerUpSettings { id = PowerUpId.Shield, cooldownSeconds = 25f, usesPerGame = 2 },
            new PowerUpSettings { id = PowerUpId.RevealNext, cooldownSeconds = 15f, usesPerGame = 3 },
            new PowerUpSettings { id = PowerUpId.GoldenBall, cooldownSeconds = 35f, usesPerGame = 2, magnitude = 3 },
            new PowerUpSettings { id = PowerUpId.FreeDaub, cooldownSeconds = 30f, usesPerGame = 2, magnitude = 2 },
            new PowerUpSettings { id = PowerUpId.ExtraTime, cooldownSeconds = 35f, usesPerGame = 2, durationSeconds = 15f }
        };
    }
}
