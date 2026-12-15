using System;
using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.Tests
{
    public sealed class EventLog : IEventPublisher
    {
        public readonly List<object> All = new List<object>();
        public void Publish<TEvent>(TEvent evt) => All.Add(evt);

        public int Count<T>()
        {
            int n = 0;
            foreach (var e in All) if (e is T) n++;
            return n;
        }

        public T Last<T>()
        {
            for (int i = All.Count - 1; i >= 0; i--) if (All[i] is T t) return t;
            throw new InvalidOperationException($"No {typeof(T).Name} published.");
        }
    }
}
