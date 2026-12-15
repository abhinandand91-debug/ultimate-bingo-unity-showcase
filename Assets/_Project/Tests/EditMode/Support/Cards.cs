using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.Tests
{
    public static class Cards
    {
        public const float Interval = 5f;

        /// <summary>Deterministic card: cell (row, col) holds col*15 + row + 1, centre is free.</summary>
        public static BingoCard Deterministic()
        {
            var v = BingoVariant.Standard75;
            var n = new int[v.CellCount];
            for (int r = 0; r < v.Rows; r++)
                for (int c = 0; c < v.Columns; c++)
                    n[v.IndexOf(r, c)] = c * 15 + r + 1;
            n[v.FreeCellIndex] = BingoCard.FreeNumber;
            return new BingoCard(v, n);
        }

        public static BingoSession TimedSession(EventLog log, float limitSeconds, params int[] calls) =>
            new BingoSession(
                Deterministic(),
                new FixedBallSequence(BingoVariant.Standard75, calls),
                new List<IPatternEvaluator> { new LinePatternEvaluator(), new FullCardPatternEvaluator() },
                new TimedScoringStrategy(new ScoringSettings()),
                new CallTimer(Interval),
                log,
                limitSeconds);

        public static BingoSession Session(EventLog log, params int[] calls) =>
            new BingoSession(
                Deterministic(),
                new FixedBallSequence(BingoVariant.Standard75, calls),
                new List<IPatternEvaluator> { new LinePatternEvaluator(), new FullCardPatternEvaluator() },
                new TimedScoringStrategy(new ScoringSettings()),
                new CallTimer(Interval),
                log);
    
        public static BingoSession ObjectiveSession(EventLog log, LevelObjective objective, params int[] calls) =>
            new BingoSession(
                Deterministic(),
                new FixedBallSequence(BingoVariant.Standard75, calls),
                new List<IPatternEvaluator> { new LinePatternEvaluator(), new FullCardPatternEvaluator() },
                new TimedScoringStrategy(new ScoringSettings()),
                new CallTimer(Interval),
                log,
                0f,
                objective);
    }
}
