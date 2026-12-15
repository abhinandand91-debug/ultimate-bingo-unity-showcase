using System.Collections.Generic;

namespace Bingo.App
{
    /// <summary>One thing that happened in the game, with a few named values. Build it with <see cref="Create"/> and <see cref="With"/>.</summary>
    public sealed class AnalyticsEvent
    {
        public string Name { get; }
        public Dictionary<string, object> Params { get; } = new Dictionary<string, object>();

        public AnalyticsEvent(string name) { Name = name; }

        public static AnalyticsEvent Create(string name) => new AnalyticsEvent(name);

        /// <summary>Adds a value (a string, number or bool) and returns the same event, so calls can be chained.</summary>
        public AnalyticsEvent With(string key, object value)
        {
            Params[key] = value;
            return this;
        }
    }
}
