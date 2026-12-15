using System;
using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>A tiny publish/subscribe hub: anything can publish an event, anything can listen for that event type.</summary>
    public sealed class EventBus : IEventPublisher, IEventSubscriber
    {
        readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        public void Publish<TEvent>(TEvent evt)
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out var list) || list.Count == 0) return;

            // Snapshot so handlers may (un)subscribe while we dispatch.
            var snapshot = list.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
                ((Action<TEvent>)snapshot[i]).Invoke(evt);
        }

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            if (!_handlers.TryGetValue(typeof(TEvent), out var list))
                _handlers[typeof(TEvent)] = list = new List<Delegate>();

            list.Add(handler);
            return new Subscription(() => list.Remove(handler));
        }

        sealed class Subscription : IDisposable
        {
            Action _onDispose;
            public Subscription(Action onDispose) { _onDispose = onDispose; }

            public void Dispose()
            {
                _onDispose?.Invoke();
                _onDispose = null;
            }
        }
    }
}
