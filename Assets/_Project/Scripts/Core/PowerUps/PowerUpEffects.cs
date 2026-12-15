using System;
using Bingo.Core.Events;

namespace Bingo.Core
{
    // The nine power-up effects, one small class each. Every effect answers three questions:
    //   CanActivate    - does using it right now make sense?
    //   Activate       - do the thing (always through the session, never touching the UI)
    //   ActiveFraction - how much of its lasting effect is left (0..1), for the button's ring
    /// <summary>Marks the live ball's cell, or failing that the first called-but-unmarked cell.</summary>
    public sealed class AutoMarkPowerUp : IPowerUp
    {
        public PowerUpId Id => PowerUpId.AutoMark;
        public bool CanActivate(IBingoSession s) => s.FindAutoMarkCell() >= 0;
        public void Activate(IBingoSession s, IEventPublisher events) => s.AutoMark();
        public float ActiveFraction(IBingoSession s) => 0f;
    }

    /// <summary>Multiplies every point earned for a limited time.</summary>
    public sealed class MultiplierPowerUp : IPowerUp
    {
        readonly int _factor;
        readonly float _seconds;

        public MultiplierPowerUp(int factor, float seconds)
        {
            _factor = Math.Max(2, factor);
            _seconds = Math.Max(0.1f, seconds);
        }

        public PowerUpId Id => PowerUpId.Multiplier;
        public bool CanActivate(IBingoSession s) => s.ScoreMultiplier == 1;
        public void Activate(IBingoSession s, IEventPublisher events) => s.ActivateMultiplier(_factor, _seconds);
        public float ActiveFraction(IBingoSession s) => s.MultiplierRemaining01;
    }

    /// <summary>Highlights every called-but-unmarked cell on the card.</summary>
    public sealed class CompassPowerUp : IPowerUp
    {
        readonly float _seconds;

        public CompassPowerUp(float seconds) { _seconds = Math.Max(0.5f, seconds); }

        public PowerUpId Id => PowerUpId.Compass;
        public bool CanActivate(IBingoSession s) => s.HasCalledUnmarkedCells();
        public void Activate(IBingoSession s, IEventPublisher events) =>
            events.Publish(new HintShown(s.FindCalledUnmarkedCells(), _seconds));
        public float ActiveFraction(IBingoSession s) => 0f;
    }

    /// <summary>Holds the ball countdown so there's more time to tap.</summary>
    public sealed class FreezePowerUp : IPowerUp
    {
        readonly float _seconds;

        public FreezePowerUp(float seconds) { _seconds = Math.Max(0.5f, seconds); }

        public PowerUpId Id => PowerUpId.Freeze;
        public bool CanActivate(IBingoSession s) => s.State == SessionState.Running && !s.IsFrozen;
        public void Activate(IBingoSession s, IEventPublisher events) => s.FreezeCalls(_seconds);
        public float ActiveFraction(IBingoSession s) => s.FreezeRemaining01;
    }

    /// <summary>The next wrong tap is free and keeps the streak.</summary>
    public sealed class ShieldPowerUp : IPowerUp
    {
        public PowerUpId Id => PowerUpId.Shield;
        public bool CanActivate(IBingoSession s) => s.State == SessionState.Running && !s.ShieldActive;
        public void Activate(IBingoSession s, IEventPublisher events) => s.ActivateShield();
        public float ActiveFraction(IBingoSession s) => s.ShieldActive ? 1f : 0f;
    }

    /// <summary>Previews the next ball (once per call).</summary>
    public sealed class RevealNextPowerUp : IPowerUp
    {
        public PowerUpId Id => PowerUpId.RevealNext;
        public bool CanActivate(IBingoSession s) => s.CanRevealNext;
        public void Activate(IBingoSession s, IEventPublisher events) => s.RevealNext();
        public float ActiveFraction(IBingoSession s) => 0f;
    }

    /// <summary>The next call is a number from your card (nearest line) that pays a multiple when tapped live.</summary>
    public sealed class GoldenBallPowerUp : IPowerUp
    {
        readonly int _factor;

        public GoldenBallPowerUp(int factor) { _factor = Math.Max(2, factor); }

        public PowerUpId Id => PowerUpId.GoldenBall;
        public bool CanActivate(IBingoSession s) => s.CanQueueGoldenBall;
        public void Activate(IBingoSession s, IEventPublisher events) => s.QueueGoldenBall(_factor);
        public float ActiveFraction(IBingoSession s) => s.GoldenQueued || s.IsCurrentGolden ? 1f : 0f;
    }

    /// <summary>Marks a few cells on your best line without them being called.</summary>
    public sealed class FreeDaubPowerUp : IPowerUp
    {
        readonly int _count;

        public FreeDaubPowerUp(int count) { _count = Math.Max(1, count); }

        public PowerUpId Id => PowerUpId.FreeDaub;
        public bool CanActivate(IBingoSession s) => s.CanFreeDaub;
        public void Activate(IBingoSession s, IEventPublisher events) => s.FreeDaub(_count);
        public float ActiveFraction(IBingoSession s) => 0f;
    }

    /// <summary>Adds seconds to the round clock.</summary>
    public sealed class ExtraTimePowerUp : IPowerUp
    {
        readonly float _seconds;

        public ExtraTimePowerUp(float seconds) { _seconds = Math.Max(1f, seconds); }

        public PowerUpId Id => PowerUpId.ExtraTime;
        public bool CanActivate(IBingoSession s) => s.CanAddTime;
        public void Activate(IBingoSession s, IEventPublisher events) => s.AddTime(_seconds);
        public float ActiveFraction(IBingoSession s) => 0f;
    }
}
