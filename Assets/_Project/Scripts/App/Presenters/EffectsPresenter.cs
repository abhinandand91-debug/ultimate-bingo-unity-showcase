using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Presenters
{
    /// <summary>Maps game events to decorative effects. Remove it and the game plays the same, just plainer.</summary>
    public sealed class EffectsPresenter : PresenterBase
    {
        public EffectsPresenter(IEffectsView view, IEventSubscriber events)
        {
            view.Clear();

            Track(events.Subscribe<CellMarked>(e =>
            {
                view.CellMarked(e.Index, e.Points, e.WasLiveBall, e.IsFreeDaub);
                if (!e.IsFreeDaub && IsMilestone(e.Streak)) view.StreakMilestone(e.Streak);
            }));
            Track(events.Subscribe<WrongMark>(e => view.CellRejected(e.Index)));
            Track(events.Subscribe<ShieldBlocked>(e => view.ShieldBlocked(e.Index)));
            Track(events.Subscribe<PatternCompleted>(e => view.LineCompleted(e.Match.Cells, e.Match.Kind == PatternKind.FullCard)));
            Track(events.Subscribe<BallCalled>(e => { if (e.IsGolden) view.GoldenBallCalled(); }));
            Track(events.Subscribe<PowerUpUsed>(e => view.PowerUpUsed(e.Id)));
            Track(events.Subscribe<FreezeChanged>(e => view.FreezeChanged(e.Frozen)));
            Track(events.Subscribe<ShieldChanged>(e => view.ShieldChanged(e.Active)));
            Track(events.Subscribe<MultiplierChanged>(e => view.MultiplierChanged(e.Factor)));
            Track(events.Subscribe<HintShown>(e => view.CompassHint(e.Cells)));
            Track(events.Subscribe<NextBallRevealed>(_ => view.NextBallRevealed()));
            Track(events.Subscribe<TimeAdded>(e => view.TimeAdded((int)e.Seconds)));
            Track(events.Subscribe<TimeWarning>(_ => view.SetTimePressure(true)));
            Track(events.Subscribe<TimeAdded>(_ => view.SetTimePressure(false)));
            Track(events.Subscribe<GameFinished>(_ => view.SetTimePressure(false)));
        }

        public static bool IsMilestone(int streak) => streak == 3 || streak == 5 || streak == 8 || (streak >= 10 && streak % 5 == 0);
    }
}
