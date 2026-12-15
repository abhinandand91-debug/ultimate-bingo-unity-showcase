using System;
using System.Collections.Generic;
using Bingo.App.Presenters;
using Bingo.App.Views;
using Bingo.Core;

namespace Bingo.App.Flow
{
    /// <summary>
    /// Connects a running session to everything on the gameplay screen (card, ball strip, HUD, power-up bar, sounds,
    /// confetti and particle effects). Normal rounds and the tutorial both use it, so they look and behave the same.
    /// </summary>
    public sealed class RoundScreen : IDisposable
    {
        readonly CallerPresenter _caller;
        readonly HudPresenter _hud;
        readonly PowerUpPresenter _powerUpBar;
        readonly PowerUpController _powerUps;
        readonly List<IDisposable> _others = new List<IDisposable>();

        public RoundScreen(IBingoSession session, GameplayViews views, IEventSubscriber events, IAudioService audio,
            PowerUpController powerUps, IInputGate gate)
        {
            _powerUps = powerUps;
            _caller = new CallerPresenter(session, views.Caller, events);
            _hud = new HudPresenter(session, views.Hud, events);
            _powerUpBar = new PowerUpPresenter(powerUps, views.PowerUpBar, events, gate);

            _others.Add(new BoardPresenter(session, views.Board, events, gate));
            _others.Add(new AudioPresenter(audio, events));
            _others.Add(new CelebrationPresenter(views.Celebration, events));
            _others.Add(new EffectsPresenter(views.Effects, events));
        }

        /// <summary>Per-frame updates of everything that shows time passing (ring, clock, cooldowns).</summary>
        public void Tick(float deltaTime)
        {
            _caller.Tick(deltaTime);
            _hud.Tick(deltaTime);
            _powerUps.Tick(deltaTime);
            _powerUpBar.Tick(deltaTime);
        }

        public void Dispose()
        {
            _caller.Dispose();
            _hud.Dispose();
            _powerUpBar.Dispose();
            foreach (var other in _others) other.Dispose();
            _others.Clear();
        }
    }
}
