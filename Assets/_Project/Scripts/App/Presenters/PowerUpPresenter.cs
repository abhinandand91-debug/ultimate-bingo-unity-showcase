using System.Collections.Generic;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Presenters
{
    /// <summary>Connects the power-up buttons to the controller and keeps their cooldown/charge display fresh.</summary>
    public sealed class PowerUpPresenter : PresenterBase, ITickable
    {
        readonly PowerUpController _controller;
        readonly IPowerUpBarView _view;
        readonly IInputGate _gate;

        public PowerUpPresenter(PowerUpController controller, IPowerUpBarView view, IEventSubscriber events, IInputGate gate = null)
        {
            _gate = gate ?? new OpenInputGate();
            _controller = controller;
            _view = view;

            var ids = new List<PowerUpId>();
            for (int i = 0; i < controller.Count; i++) ids.Add(controller.IdAt(i));
            view.Build(ids);
            view.SetInteractable(true);
            view.Clicked += OnClicked;

            Track(events.Subscribe<PowerUpUsed>(e => _view.PlayUsed(e.Id)));
            Track(events.Subscribe<GameFinished>(_ => _view.SetInteractable(false)));
            Tick(0f);
        }

        void OnClicked(PowerUpId id)
        {
            if (!_gate.CanUsePowerUp(id) || !_controller.TryUse(id)) _view.PlayDenied(id);
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _controller.Count; i++)
            {
                var s = _controller.StatusAt(i);
                _view.SetStatus(s.Id, s.Ready, s.Cooldown01, s.UsesLeft, s.Active01);
            }
        }

        public override void Dispose()
        {
            _view.Clicked -= OnClicked;
            base.Dispose();
        }
    }
}
