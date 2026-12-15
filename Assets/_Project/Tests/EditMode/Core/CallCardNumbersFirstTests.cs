using System.Collections.Generic;
using System.Linq;
using Bingo.App;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    /// <summary>The testing shortcut that calls the card's own numbers first (off by default).</summary>
    public class CallCardNumbersFirstTests
    {
        GameConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GameConfig>();
            _config.roundSeconds = 0f;   // no time limit, so all 75 balls get called
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void IsOffByDefault() => Assert.IsFalse(_config.callCardNumbersFirst);

        [Test]
        public void On_CallsTheCardRowByRow_ThenEverythingElseOnce()
        {
            _config.callCardNumbersFirst = true;
            var session = new GameSessionFactory(_config, new EventBus()).Create();
            var expected = new List<int>();
            for (int i = 0; i < session.Card.Size; i++)
                if (!session.Card.IsFree(i)) expected.Add(session.Card.NumberAt(i));

            session.Start();
            for (int step = 0; step < 80 && session.CalledBalls.Count < 75; step++) session.Tick(_config.callIntervalSeconds + 0.01f);

            Assert.AreEqual(75, session.CalledBalls.Count);
            for (int i = 0; i < expected.Count; i++) Assert.AreEqual(expected[i], session.CalledBalls[i].Number, $"call #{i + 1}");
            Assert.AreEqual(75, session.CalledBalls.Select(b => b.Number).Distinct().Count());
        }

        [Test]
        public void Off_LeavesTheOrderRandom()
        {
            _config.randomSeed = 5;
            var session = new GameSessionFactory(_config, new EventBus()).Create();
            session.Start();
            for (int i = 0; i < 30; i++) session.Tick(_config.callIntervalSeconds + 0.01f);

            var cardOrder = new List<int>();
            for (int i = 0; i < session.Card.Size; i++)
                if (!session.Card.IsFree(i)) cardOrder.Add(session.Card.NumberAt(i));
            bool sameAsCard = true;
            for (int i = 0; i < 24 && i < session.CalledBalls.Count; i++) sameAsCard &= session.CalledBalls[i].Number == cardOrder[i];
            Assert.IsFalse(sameAsCard);
        }
    }
}
