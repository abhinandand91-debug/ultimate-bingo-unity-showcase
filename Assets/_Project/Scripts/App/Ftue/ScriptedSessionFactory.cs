using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.App
{
    /// <summary>Creates the tutorial round: the normal rules on a fixed card with a scripted call order.</summary>
    public sealed class ScriptedSessionFactory : IGameSessionFactory
    {
        readonly IEventPublisher _events;
        readonly BingoVariant _variant;

        public ScriptedSessionFactory(IEventPublisher events, BingoVariant variant = null)
        {
            _events = events;
            _variant = variant ?? BingoVariant.Standard75;
        }

        public IBingoSession Create()
        {
            var card = new BingoCard(_variant, FtueScenario.Card);
            var sequence = new ScriptedBallSequence(_variant, FtueScenario.Calls);
            var evaluators = new List<IPatternEvaluator> { new LinePatternEvaluator(), new FullCardPatternEvaluator() };

            return new BingoSession(card, sequence, evaluators, new TimedScoringStrategy(new ScoringSettings()),
                new CallTimer(FtueScenario.CallIntervalSeconds), _events, FtueScenario.RoundSeconds, FtueScenario.Objective);
        }
    }
}
