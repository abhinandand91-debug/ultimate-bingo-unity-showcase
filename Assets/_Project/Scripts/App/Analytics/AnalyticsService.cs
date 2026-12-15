using System;
using System.Collections.Generic;

namespace Bingo.App
{
    /// <summary>
    /// The real analytics service. It only records events once the player has agreed (<see cref="IAnalyticsConsent"/>),
    /// adds a session id, a counter and a time to each event, and sends them to the sinks in small batches.
    /// It never records anything personal: only what the game itself did.
    /// </summary>
    public sealed class AnalyticsService : IAnalyticsService
    {
        const int BatchSize = 20;

        readonly IAnalyticsConsent _consent;
        readonly IReadOnlyList<IAnalyticsSink> _sinks;
        readonly Func<DateTime> _utcNow;
        readonly IReadOnlyDictionary<string, object> _common;
        readonly List<string> _queue = new List<string>();
        readonly string _sessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
        int _sequence;

        /// <param name="common">Values added to every event, such as the app version and platform.</param>
        public AnalyticsService(IAnalyticsConsent consent, IReadOnlyList<IAnalyticsSink> sinks, Func<DateTime> utcNow = null,
            IReadOnlyDictionary<string, object> common = null)
        {
            _common = common ?? new Dictionary<string, object>();
            _consent = consent;
            _sinks = sinks ?? new IAnalyticsSink[0];
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public string SessionId => _sessionId;
        public int Pending => _queue.Count;

        public void Track(AnalyticsEvent analyticsEvent)
        {
            if (analyticsEvent == null || _consent.State != ConsentState.Granted) return;

            // Every event carries the same three bookkeeping values, so a session can be put back in order later.
            var values = new Dictionary<string, object>(analyticsEvent.Params);
            foreach (var pair in _common) values[pair.Key] = pair.Value;
            values = new Dictionary<string, object>(values)
            {
                ["session"] = _sessionId,
                ["seq"] = ++_sequence,
                ["time"] = _utcNow().ToString("yyyy-MM-dd'T'HH':'mm':'ss'Z'", System.Globalization.CultureInfo.InvariantCulture)
            };
            _queue.Add(AnalyticsJson.Serialize(analyticsEvent.Name, values));

            if (_queue.Count >= BatchSize) Flush();
        }

        public void Flush()
        {
            if (_queue.Count == 0) return;

            var batch = _queue.ToArray();
            _queue.Clear();
            foreach (var sink in _sinks) sink.Send(batch);
        }
    }
}
