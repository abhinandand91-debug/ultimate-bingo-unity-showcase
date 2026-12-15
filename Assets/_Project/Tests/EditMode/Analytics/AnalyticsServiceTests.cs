using System;
using System.Collections.Generic;
using Bingo.App;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class AnalyticsServiceTests
    {
        MemoryAnalyticsConsent _consent;
        MemoryAnalyticsSink _sink;
        AnalyticsService _analytics;
        DateTime _now;

        [SetUp]
        public void SetUp()
        {
            _now = new DateTime(2026, 10, 13, 12, 0, 0, DateTimeKind.Utc);
            _consent = new MemoryAnalyticsConsent(ConsentState.Granted);
            _sink = new MemoryAnalyticsSink();
            _analytics = new AnalyticsService(_consent, new[] { _sink }, () => _now,
                new Dictionary<string, object> { ["platform"] = "TestPlatform", ["version"] = "1.2.3" });
        }

        [Test]
        public void NothingIsRecorded_UntilThePlayerAgrees()
        {
            foreach (var state in new[] { ConsentState.Unknown, ConsentState.Denied })
            {
                var consent = new MemoryAnalyticsConsent(state);
                var service = new AnalyticsService(consent, new[] { _sink });
                service.Track("something");
                service.Flush();
                Assert.AreEqual(0, service.Pending, state.ToString());
            }
            Assert.IsEmpty(_sink.Events);
        }

        [Test]
        public void AgreeingLaterStartsTheRecording_AndWithdrawingStopsIt()
        {
            var consent = new MemoryAnalyticsConsent();
            var service = new AnalyticsService(consent, new[] { _sink });

            service.Track("before");
            consent.Grant();
            service.Track("during");
            consent.Deny();
            service.Track("after");
            service.Flush();

            Assert.AreEqual(1, _sink.Events.Count);
            StringAssert.Contains("\"event\":\"during\"", _sink.Events[0]);
        }

        [Test]
        public void EveryEventCarriesTheSessionIdSequenceTimeAndCommonValues()
        {
            _analytics.Track(AnalyticsEvent.Create("round_start").With("level", 3).With("objective", "Lines"));
            _analytics.Flush();

            string json = _sink.Events[0];
            StringAssert.Contains("\"event\":\"round_start\"", json);
            StringAssert.Contains("\"level\":3", json);
            StringAssert.Contains("\"objective\":\"Lines\"", json);
            StringAssert.Contains("\"platform\":\"TestPlatform\"", json);
            StringAssert.Contains("\"version\":\"1.2.3\"", json);
            StringAssert.Contains("\"time\":\"2026-10-13T12:00:00Z\"", json);
            StringAssert.Contains("\"seq\":1", json);
            StringAssert.Contains("\"session\":\"" + _analytics.SessionId + "\"", json);
        }

        [Test]
        public void TheSequenceCounts_SoASessionCanBePutBackInOrder()
        {
            _analytics.Track("a");
            _analytics.Track("b");
            _analytics.Track("c");
            _analytics.Flush();

            StringAssert.Contains("\"seq\":1", _sink.Events[0]);
            StringAssert.Contains("\"seq\":2", _sink.Events[1]);
            StringAssert.Contains("\"seq\":3", _sink.Events[2]);
        }

        [Test]
        public void EventsAreSentInBatches_NotOneByOne()
        {
            for (int i = 0; i < 19; i++) _analytics.Track("e");
            Assert.AreEqual(0, _sink.Batches, "a batch is only sent when it is full or flushed");
            _analytics.Track("e");
            Assert.AreEqual(1, _sink.Batches);
            Assert.AreEqual(20, _sink.Events.Count);
            Assert.AreEqual(0, _analytics.Pending);
        }

        [Test]
        public void FlushSendsWhatIsWaiting_AndDoesNothingWhenEmpty()
        {
            _analytics.Track("x");
            _analytics.Flush();
            _analytics.Flush();
            Assert.AreEqual(1, _sink.Batches);
        }

        [Test]
        public void EverySinkReceivesTheSameBatch()
        {
            var other = new MemoryAnalyticsSink();
            var service = new AnalyticsService(_consent, new IAnalyticsSink[] { _sink, other });
            service.Track("x");
            service.Flush();
            Assert.AreEqual(1, _sink.Events.Count);
            Assert.AreEqual(1, other.Events.Count);
        }
    }

    public class AnalyticsJsonTests
    {
        static string Json(string name, params (string, object)[] values)
        {
            var dict = new Dictionary<string, object>();
            foreach (var (k, v) in values) dict[k] = v;
            return AnalyticsJson.Serialize(name, dict);
        }

        [Test]
        public void WritesStringsNumbersAndBooleans()
        {
            Assert.AreEqual("{\"event\":\"e\",\"a\":1,\"b\":\"x\",\"c\":true,\"d\":2.5}", Json("e", ("a", 1), ("b", "x"), ("c", true), ("d", 2.5f)));
        }

        [Test]
        public void EscapesQuotesBackslashesAndNewlines()
        {
            string json = Json("e", ("text", "say \"hi\"\\\n"));
            StringAssert.Contains("\"text\":\"say \\\"hi\\\"\\\\\\n\"", json);
        }

        [Test]
        public void NumbersIgnoreTheDevicesLanguage()
        {
            var old = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                StringAssert.Contains("\"v\":1.5", Json("e", ("v", 1.5f)), "a decimal comma would break the JSON");
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        }

        [Test]
        public void NullAndNotANumber_BecomeNull()
        {
            string json = Json("e", ("a", null), ("b", float.NaN), ("c", double.PositiveInfinity));
            StringAssert.Contains("\"a\":null", json);
            StringAssert.Contains("\"b\":null", json);
            StringAssert.Contains("\"c\":null", json);
        }

        [Test]
        public void EnumsAreWrittenAsTheirNames()
        {
            StringAssert.Contains("\"s\":\"Granted\"", Json("e", ("s", ConsentState.Granted)));
        }
    }
}
