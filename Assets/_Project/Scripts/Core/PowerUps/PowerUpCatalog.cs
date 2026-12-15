using System;
using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>Maps a power-up id to a factory. Register your own to extend the game.</summary>
    public sealed class PowerUpCatalog
    {
        readonly Dictionary<PowerUpId, Func<PowerUpSettings, IPowerUp>> _factories =
            new Dictionary<PowerUpId, Func<PowerUpSettings, IPowerUp>>();

        public PowerUpCatalog Register(PowerUpId id, Func<PowerUpSettings, IPowerUp> factory)
        {
            _factories[id] = factory;
            return this;
        }

        public IPowerUp Create(PowerUpSettings settings)
        {
            if (!_factories.TryGetValue(settings.id, out var factory))
                throw new InvalidOperationException($"No power-up registered for {settings.id}.");
            return factory(settings);
        }

        public static PowerUpCatalog CreateDefault() => new PowerUpCatalog()
            .Register(PowerUpId.AutoMark, _ => new AutoMarkPowerUp())
            .Register(PowerUpId.Multiplier, s => new MultiplierPowerUp(s.magnitude, s.durationSeconds))
            .Register(PowerUpId.Compass, s => new CompassPowerUp(s.durationSeconds))
            .Register(PowerUpId.Freeze, s => new FreezePowerUp(s.durationSeconds))
            .Register(PowerUpId.Shield, _ => new ShieldPowerUp())
            .Register(PowerUpId.RevealNext, _ => new RevealNextPowerUp())
            .Register(PowerUpId.GoldenBall, s => new GoldenBallPowerUp(s.magnitude))
            .Register(PowerUpId.FreeDaub, s => new FreeDaubPowerUp(s.magnitude))
            .Register(PowerUpId.ExtraTime, s => new ExtraTimePowerUp(s.durationSeconds));
    }
}
