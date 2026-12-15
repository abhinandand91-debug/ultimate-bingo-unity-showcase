using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.App
{
    /// <summary>Composes a standard 75-ball session from config. Replace to change variant, patterns or scoring.</summary>
    public sealed class GameSessionFactory : IGameSessionFactory
    {
        readonly GameConfig _config;
        readonly IEventPublisher _events;
        readonly BingoVariant _variant;
        readonly ILevelContext _levels;

        public GameSessionFactory(GameConfig config, IEventPublisher events, BingoVariant variant = null, ILevelContext levels = null)
        {
            _levels = levels;
            _config = config;
            _events = events;
            _variant = variant ?? BingoVariant.Standard75;
        }

        public IBingoSession Create()
        {
            IRandom random = _config.randomSeed == 0 ? new DefaultRandom() : new DefaultRandom(_config.randomSeed);

            var card = new StandardCardGenerator(random).Generate(_variant);
            List<int> callFirst = null;
            if (_config.callCardNumbersFirst)
            {
                callFirst = new List<int>(card.Size);
                for (int i = 0; i < card.Size; i++)
                    if (!card.IsFree(i)) callFirst.Add(card.NumberAt(i));
            }
            var level = _levels?.Current;
            var favoured = new List<int>(card.Size);
            for (int i = 0; i < card.Size; i++)
                if (!card.IsFree(i)) favoured.Add(card.NumberAt(i));
            var sequence = new ShuffledBallSequence(_variant, random, callFirst, favoured, level?.cardBias ?? 0f);
            var evaluators = new List<IPatternEvaluator> { new LinePatternEvaluator(), new FullCardPatternEvaluator() };
            var scoring = new TimedScoringStrategy(_config.scoring);
            var timer = new CallTimer(level?.callIntervalSeconds ?? _config.callIntervalSeconds);
            float roundSeconds = level?.roundSeconds ?? _config.roundSeconds;

            return new BingoSession(card, sequence, evaluators, scoring, timer, _events, roundSeconds, level?.Objective);
        }
    }
}
