using System;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Presenters
{
    /// <summary>Card display + player input. The only presenter that talks back into the session.</summary>
    public sealed class BoardPresenter : PresenterBase
    {
        readonly IBingoSession _session;
        readonly IBoardView _view;
        readonly IInputGate _gate;

        public BoardPresenter(IBingoSession session, IBoardView view, IEventSubscriber events, IInputGate gate = null)
        {
            _gate = gate ?? new OpenInputGate();
            _session = session;
            _view = view;

            var card = session.Card;
            view.Build(card.Variant.Rows, card.Variant.Columns, card.Variant.Letters);
            for (int i = 0; i < card.Size; i++)
            {
                bool free = card.IsFree(i);
                view.SetNumber(i, free ? "FREE" : card.NumberAt(i).ToString());
                view.SetState(i, free ? CellVisualState.Free : CellVisualState.Idle);
            }
            view.SetInteractable(true);
            view.CellClicked += OnCellClicked;

            Track(events.Subscribe<CellMarked>(e => _view.SetState(e.Index, CellVisualState.Marked)));
            Track(events.Subscribe<WrongMark>(e => _view.PlayWrongFeedback(e.Index)));
            Track(events.Subscribe<PatternCompleted>(e => _view.HighlightCells(e.Match.Cells)));
            Track(events.Subscribe<HintShown>(e => _view.ShowHint(e.Cells, e.Seconds)));
            Track(events.Subscribe<ShieldBlocked>(e => _view.PlayShieldFeedback(e.Index)));
            Track(events.Subscribe<NextBallRevealed>(e =>
            {
                // If the upcoming number is on the card, pulse that cell so the player is ready for it.
                int index = _session.Card.IndexOf(e.Ball.Number);
                if (index >= 0 && !_session.Card.IsMarked(index)) _view.ShowHint(new[] { index }, 4f);
            }));
            Track(events.Subscribe<NearWinChanged>(e => _view.SetNearWinCells(e.Cells)));
            Track(events.Subscribe<GameFinished>(_ =>
            {
                _view.SetInteractable(false);
                _view.SetNearWinCells(new int[0]);
            }));
        }

        void OnCellClicked(int index)
        {
            if (_gate.CanTapCell(index)) _session.TryMark(index);   // the tutorial only lets the taught tap through
        }

        public override void Dispose()
        {
            _view.CellClicked -= OnCellClicked;
            base.Dispose();
        }
    }
}
