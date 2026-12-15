using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Presenters
{
    /// <summary>Score, streak, clock, objective line and the short floating messages ("toasts").</summary>
    public sealed class HudPresenter : PresenterBase, ITickable
    {
        readonly IBingoSession _session;
        readonly IHudView _view;

        public HudPresenter(IBingoSession session, IHudView view, IEventSubscriber events)
        {
            _session = session;
            _view = view;

            ShowStartingValues();
            ListenForNumbers(events);
            ListenForMessages(events);
        }

        /// <summary>Fills the HUD before the first frame: a clean slate, the full round time and the empty objective.</summary>
        void ShowStartingValues()
        {
            _view.Clear();
            Tick(0f);

            ObjectiveEvaluator.Progress(_session.Objective, _session.Card, _session.Score, out int current, out int target);
            _view.SetObjective(ObjectiveText.Progress(_session.Objective, current, target));
        }

        /// <summary>Keeps the numbers on the HUD in step with the game.</summary>
        void ListenForNumbers(IEventSubscriber events)
        {
            Track(events.Subscribe<ScoreChanged>(e => { _view.SetScore(e.Score); _view.SetStreak(e.Streak); }));
            Track(events.Subscribe<BallCalled>(e => _view.SetProgress(e.CalledCount, e.TotalBalls)));
            Track(events.Subscribe<ObjectiveProgressed>(e =>
                _view.SetObjective(ObjectiveText.Progress(_session.Objective, e.Current, e.Target))));
        }

        /// <summary>Shows a short message for the moments the player should notice.</summary>
        void ListenForMessages(IEventSubscriber events)
        {
            Track(events.Subscribe<CellMarked>(e =>
            {
                if (e.IsFreeDaub) return;   // the power-up's own message already covers it
                _view.ShowToast(e.WasLiveBall ? $"+{e.Points}" : $"+{e.Points} late", e.WasLiveBall ? ToastKind.Positive : ToastKind.Info);
            }));
            Track(events.Subscribe<BallCalled>(e =>
            {
                if (e.IsGolden) _view.ShowToast("GOLDEN BALL!", ToastKind.Bingo);
            }));
            Track(events.Subscribe<TimeAdded>(e => _view.ShowToast($"+{(int)e.Seconds}s TIME!", ToastKind.Positive)));
            Track(events.Subscribe<WrongMark>(e => _view.ShowToast($"-{e.Penalty}  Not called yet!", ToastKind.Negative)));
            Track(events.Subscribe<BallMissed>(_ => _view.ShowToast("Missed!", ToastKind.Info)));
            Track(events.Subscribe<ShieldBlocked>(_ => _view.ShowToast("BLOCKED!", ToastKind.Positive)));
            Track(events.Subscribe<MultiplierChanged>(e =>
            {
                if (e.Factor > 1) _view.ShowToast($"x{e.Factor} SCORE!", ToastKind.Bingo);
            }));
            Track(events.Subscribe<PowerUpUsed>(e =>
            {
                string text = PowerUpToast(e.Id);
                if (text != null) _view.ShowToast(text, e.Id == PowerUpId.GoldenBall ? ToastKind.Bingo : ToastKind.Info);
            }));
            Track(events.Subscribe<PowerUpDenied>(e =>
            {
                if (e.OutOfCharges) _view.ShowToast($"OUT OF {PowerUpNames.Display(e.Id).ToUpper()}", ToastKind.Negative);
            }));
            Track(events.Subscribe<PatternCompleted>(e =>
                _view.ShowToast(e.Match.Kind == PatternKind.FullCard ? $"BLACKOUT!  +{e.Points}" : $"BINGO!  +{e.Points}", ToastKind.Bingo)));
        }

        /// <summary>The message for a used power-up, or null when its own effect already says enough.</summary>
        static string PowerUpToast(PowerUpId id)
        {
            switch (id)
            {
                case PowerUpId.AutoMark: return "AUTO MARK!";
                case PowerUpId.Compass: return "HINT!";
                case PowerUpId.Freeze: return "FREEZE!";
                case PowerUpId.Shield: return "SHIELD UP!";
                case PowerUpId.FreeDaub: return "FREE DAUB!";
                case PowerUpId.GoldenBall: return "GOLDEN BALL NEXT!";
                default: return null;
            }
        }

        public void Tick(float deltaTime)
        {
            if (_session.State == SessionState.Finished) return;

            // With a time limit the clock counts down (and turns urgent near the end); otherwise it counts up.
            if (_session.HasTimeLimit)
            {
                float secondsLeft = _session.RemainingSeconds;
                _view.SetClock((int)System.Math.Ceiling(secondsLeft), secondsLeft <= BingoSession.WarningSeconds);
            }
            else
            {
                _view.SetClock((int)_session.ElapsedSeconds, false);
            }
        }
    }
}
