using System;
using System.Collections.Generic;
using Bingo.Core;
using Bingo.Core.Events;
using Swip;

namespace Bingo.Bootstrap
{
    /// <summary>Reports the game to the Swip feed: started, the score as it changes, and game over.</summary>
    public sealed class SwipPresenter : IDisposable
    {
        readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        public SwipPresenter(IEventSubscriber events)
        {
            _subscriptions.Add(events.Subscribe<GameStarted>(_ => SwipBridge.Ready()));
            _subscriptions.Add(events.Subscribe<ScoreChanged>(e => SwipBridge.Score(e.Score)));
            _subscriptions.Add(events.Subscribe<GameFinished>(e => SwipBridge.GameOver(e.Score)));
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
        }
    }
}
