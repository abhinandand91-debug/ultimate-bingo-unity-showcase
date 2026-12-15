using System;
using System.Collections.Generic;

namespace Bingo.App.Presenters
{
    /// <summary>Base class that owns event subscriptions so every presenter cleans up the same way.</summary>
    public abstract class PresenterBase : IDisposable
    {
        readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        protected void Track(IDisposable subscription) => _subscriptions.Add(subscription);

        public virtual void Dispose()
        {
            for (int i = 0; i < _subscriptions.Count; i++) _subscriptions[i].Dispose();
            _subscriptions.Clear();
        }
    }
}
