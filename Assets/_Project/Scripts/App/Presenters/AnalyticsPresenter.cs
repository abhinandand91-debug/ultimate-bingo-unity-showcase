using System;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Presenters
{
    /// <summary>
    /// Turns what happens in a round into analytics events. Like every presenter it only listens: remove it and the game
    /// plays the same, it just stops reporting.
    /// </summary>
    public sealed class AnalyticsPresenter : PresenterBase
    {
        public AnalyticsPresenter(IAnalyticsService analytics, IEventSubscriber events, Func<PowerUpId, int> chargesLeft)
        {
            Track(events.Subscribe<PowerUpUsed>(e =>
                analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.PowerUpUsed)
                    .With("power_up", e.Id.ToString())
                    .With("charges_left", chargesLeft?.Invoke(e.Id) ?? -1))));

            Track(events.Subscribe<PowerUpDenied>(e =>
                analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.PowerUpDenied)
                    .With("power_up", e.Id.ToString())
                    .With("out_of_charges", e.OutOfCharges))));

            Track(events.Subscribe<PatternCompleted>(e =>
                analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.PatternCompleted)
                    .With("kind", e.Match.Kind.ToString())
                    .With("points", e.Points))));
        }
    }
}
