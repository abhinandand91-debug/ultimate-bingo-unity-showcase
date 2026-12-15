using System;
using System.Collections.Generic;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App
{
    /// <summary>
    /// Runs the tutorial: shows one <see cref="FtueStep"/> at a time, listens to the real game events to see when the
    /// player did what the step asked, and acts as the input gate so only that one action is possible.
    /// It never changes the game rules itself; it only decides when the round may run and what may be tapped.
    /// </summary>
    public sealed class FtueDirector : IInputGate, IDisposable
    {
        readonly IReadOnlyList<FtueStep> _steps;
        readonly IBingoSession _session;
        readonly IFtueView _view;
        readonly IEventSubscriber _events;
        readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        int _index = -1;
        float _secondsLeft;
        bool _ended;

        /// <summary>The player reached the last step and pressed its button.</summary>
        public event Action Completed;
        /// <summary>The player pressed one of the tutorial's own buttons (Continue or Skip).</summary>
        public event Action ButtonPressed;

        /// <summary>The player chose Skip.</summary>
        public event Action Skipped;
        /// <summary>A step was put on screen (its number, starting at 1). Used for analytics: where do players drop out?</summary>
        public event Action<int> StepShown;

        /// <summary>The number of the step on screen (1-based), or 0 before the start.</summary>
        public int CurrentNumber => _index + 1 > _steps.Count ? _steps.Count : Math.Max(0, _index + 1);

        public FtueDirector(IReadOnlyList<FtueStep> steps, IBingoSession session, IEventSubscriber events, IFtueView view)
        {
            _steps = steps;
            _session = session;
            _events = events;
            _view = view ?? new NullFtueView();
        }

        /// <summary>The step being shown, or null before the start / after the end.</summary>
        public FtueStep Current => !_ended && _index >= 0 && _index < _steps.Count ? _steps[_index] : null;

        /// <summary>False while the player is reading or has to act; true only while the lesson waits for a ball to be called.</summary>
        public bool GameIsPaused => !_ended && !(Current?.GameRuns ?? false);

        public bool IsEnded => _ended;

        public void Start()
        {
            _view.ContinueClicked += OnContinue;
            _view.SkipClicked += OnSkip;

            _subscriptions.Add(_events.Subscribe<CellMarked>(OnCellMarked));
            _subscriptions.Add(_events.Subscribe<BallCalled>(OnBallCalled));
            _subscriptions.Add(_events.Subscribe<PowerUpUsed>(OnPowerUpUsed));

            GoTo(0);
        }

        /// <summary>Call every frame (with real time, even while the game is paused) so timed steps can finish.</summary>
        public void Tick(float deltaTime)
        {
            var step = Current;
            if (step == null || step.Advance != FtueAdvance.WaitSeconds) return;

            _secondsLeft -= deltaTime;
            if (_secondsLeft <= 0f) Next();
        }

        // ───────────────────────── input gate ─────────────────────────

        public bool CanTapCell(int cellIndex)
        {
            var step = Current;
            return step != null && step.Advance == FtueAdvance.MarkNumber && _session.Card.NumberAt(cellIndex) == step.Number;
        }

        public bool CanUsePowerUp(PowerUpId id)
        {
            var step = Current;
            return step != null && step.Advance == FtueAdvance.UsePowerUp && step.PowerUp == id;
        }

        // ───────────────────────── moving through the steps ─────────────────────────

        void OnCellMarked(CellMarked e)
        {
            var step = Current;
            if (step != null && step.Advance == FtueAdvance.MarkNumber && _session.Card.NumberAt(e.Index) == step.Number) Next();
        }

        void OnBallCalled(BallCalled e)
        {
            var step = Current;
            if (step != null && step.Advance == FtueAdvance.WaitForBall && e.Ball.Number == step.Number) Next();
        }

        void OnPowerUpUsed(PowerUpUsed e)
        {
            var step = Current;
            if (step != null && step.Advance == FtueAdvance.UsePowerUp && e.Id == step.PowerUp) Next();
        }

        void OnContinue()
        {
            ButtonPressed?.Invoke();
            var step = Current;
            if (step != null && step.Advance == FtueAdvance.Continue) Next();
        }

        void OnSkip()
        {
            if (_ended) return;
            ButtonPressed?.Invoke();
            End();
            Skipped?.Invoke();
        }

        void Next() => GoTo(_index + 1);

        void GoTo(int index)
        {
            _index = index;
            if (index >= _steps.Count)
            {
                End();
                Completed?.Invoke();
                return;
            }

            var step = _steps[index];
            _secondsLeft = step.Seconds;
            _view.Show(BuildInfo(step, index));
            StepShown?.Invoke(index + 1);
        }

        void End()
        {
            _ended = true;
            _view.Hide();
        }

        // ───────────────────────── what the view needs ─────────────────────────

        FtueStepInfo BuildInfo(FtueStep step, int index)
        {
            bool isWait = step.GameRuns;
            var info = new FtueStepInfo
            {
                Number = index + 1,
                Total = _steps.Count,
                Title = step.Title,
                Body = step.Body,
                Target = step.Target,
                PowerUp = step.TargetPowerUp,
                CellIndex = step.Target == FtueTarget.Cell ? _session.Card.IndexOf(step.TargetNumber) : -1,
                Dim = !isWait,                                           // waiting steps are only a small hint
                ShowContinue = step.Advance == FtueAdvance.Continue,
                ContinueLabel = step.ContinueLabel,
                ShowHand = step.Advance == FtueAdvance.MarkNumber || step.Advance == FtueAdvance.UsePowerUp
            };

            if (step.ListedPowerUps != null)
            {
                var rows = new List<FtuePowerUpRow>();
                foreach (var id in step.ListedPowerUps)
                    rows.Add(new FtuePowerUpRow(id, PowerUpNames.Display(id), PowerUpNames.Description(id)));
                info.PowerUpRows = rows;
            }
            return info;
        }

        public void Dispose()
        {
            _view.ContinueClicked -= OnContinue;
            _view.SkipClicked -= OnSkip;
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
        }
    }
}
