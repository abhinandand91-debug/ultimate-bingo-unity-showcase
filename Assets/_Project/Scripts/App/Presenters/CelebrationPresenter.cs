using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Presenters
{
    /// <summary>Fires confetti when a pattern is completed. Remove it and the game just has no confetti.</summary>
    public sealed class CelebrationPresenter : PresenterBase
    {
        public CelebrationPresenter(ICelebrationView view, IEventSubscriber events)
        {
            Track(events.Subscribe<PatternCompleted>(e =>
                view.Celebrate(e.Match.Kind == PatternKind.FullCard ? CelebrationKind.Blackout : CelebrationKind.Line)));
        }
    }
}
