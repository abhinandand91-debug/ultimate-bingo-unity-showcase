using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Presenters
{
    /// <summary>Live ball, countdown ring and the sliding ball strip.</summary>
    public sealed class CallerPresenter : PresenterBase, ITickable
    {
        readonly IBingoSession _session;
        readonly ICallerView _view;

        public CallerPresenter(IBingoSession session, ICallerView view, IEventSubscriber events)
        {
            _session = session;
            _view = view;

            view.Clear();
            Track(events.Subscribe<BallCalled>(e =>
            {
                _view.PushBall(e.Ball, e.IsGolden);
                UpdateHot();
            }));
            Track(events.Subscribe<NearWinChanged>(_ => UpdateHot()));
            Track(events.Subscribe<CellMarked>(_ => UpdateHot()));
            Track(events.Subscribe<NextBallRevealed>(e => _view.ShowNextPreview(e.Ball, e.IsGolden)));
            Track(events.Subscribe<GameFinished>(_ =>
            {
                _view.SetTimer(0f);
                _view.SetLiveBallHot(false);
            }));
        }

        /// <summary>The live ball glows when its number is exactly the one a line (or the goal) is waiting for.</summary>
        void UpdateHot()
        {
            bool hot = false;
            if (_session.CurrentBall.HasValue && _session.State == SessionState.Running)
            {
                int cell = _session.Card.IndexOf(_session.CurrentBall.Value.Number);
                if (cell >= 0 && !_session.Card.IsMarked(cell))
                    foreach (int near in _session.NearWinCells)
                        if (near == cell) { hot = true; break; }
            }
            _view.SetLiveBallHot(hot);
        }

        public void Tick(float deltaTime)
        {
            if (_session.State != SessionState.Running) return;

            _view.SetFrozen(_session.IsFrozen);
            _view.SetTimer(_session.TimeNormalized);
        }
    }
}
