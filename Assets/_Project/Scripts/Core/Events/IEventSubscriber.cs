using System;

namespace Bingo.Core
{
    /// <summary>The listening half of the event bus: subscribe to an event type (dispose the result to stop).</summary>
    public interface IEventSubscriber
    {
        IDisposable Subscribe<TEvent>(Action<TEvent> handler);
    }
}
