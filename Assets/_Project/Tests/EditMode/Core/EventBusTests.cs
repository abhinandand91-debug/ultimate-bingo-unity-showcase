using Bingo.Core;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class EventBusTests
    {
        struct Ping { public int Value; }

        [Test]
        public void Subscribers_ReceiveEvents_UntilDisposed()
        {
            var bus = new EventBus();
            int sum = 0;
            var sub = bus.Subscribe<Ping>(p => sum += p.Value);

            bus.Publish(new Ping { Value = 2 });
            sub.Dispose();
            bus.Publish(new Ping { Value = 5 });

            Assert.AreEqual(2, sum);
        }

        [Test]
        public void HandlerMayUnsubscribe_WhileDispatching()
        {
            var bus = new EventBus();
            int calls = 0;
            System.IDisposable sub = null;
            sub = bus.Subscribe<Ping>(_ => { calls++; sub.Dispose(); });

            bus.Publish(new Ping());
            bus.Publish(new Ping());

            Assert.AreEqual(1, calls);
        }
    }
}
