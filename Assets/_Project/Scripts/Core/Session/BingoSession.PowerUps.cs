using System;
using System.Collections.Generic;
using Bingo.Core.Events;

namespace Bingo.Core
{
    // Power-up hooks: each public method here is called by an IPowerUp effect and changes the running round.
    public sealed partial class BingoSession
    {
        public void ActivateMultiplier(int factor, float seconds)
        {
            if (State != SessionState.Running) return;
            ScoreMultiplier = Math.Max(1, factor);
            _multiplierDuration = _multiplierRemaining = seconds;
            _events.Publish(new MultiplierChanged(ScoreMultiplier, seconds));
        }

        /// <summary>Adds seconds to the round clock (and re-arms the final-countdown warnings).</summary>
        public void AddTime(float seconds)
        {
            if (State != SessionState.Running || !HasTimeLimit || seconds <= 0f) return;
            _bonusSeconds += seconds;
            _lastWarningSecond = int.MaxValue;
            _events.Publish(new TimeAdded(seconds, RemainingSeconds));
        }

        public bool CanAddTime => State == SessionState.Running && HasTimeLimit;

        /// <summary>
        /// Cells still to mark, ordered by how close their line is to completion (nearest first), so power-ups
        /// that help the player always push the most promising line forward.
        /// </summary>
        List<int> UnmarkedCellsByLineProgress()
        {
            var ordered = new List<int>();
            var seen = new HashSet<int>();
            var remaining = new List<(int count, int order, List<int> cells)>();

            for (int i = 0; i < _lines.Count; i++)
            {
                var cells = new List<int>();
                foreach (int c in _lines[i].Cells)
                    if (!Card.IsMarked(c)) cells.Add(c);
                if (cells.Count > 0) remaining.Add((cells.Count, i, cells));
            }

            remaining.Sort((a, b) => a.count != b.count ? a.count.CompareTo(b.count) : a.order.CompareTo(b.order));
            foreach (var line in remaining)
                foreach (int c in line.cells)
                    if (seen.Add(c)) ordered.Add(c);
            return ordered;
        }

        public bool CanFreeDaub
        {
            get
            {
                if (State != SessionState.Running) return false;
                for (int i = 0; i < Card.Size; i++)
                    if (!Card.IsMarked(i)) return true;
                return false;
            }
        }

        /// <summary>Marks up to <paramref name="count"/> unmarked cells on the best line, called or not. Returns how many.</summary>
        public int FreeDaub(int count)
        {
            if (State != SessionState.Running || count <= 0) return 0;

            int marked = 0;
            foreach (int index in UnmarkedCellsByLineProgress())
            {
                if (marked >= count) break;

                int points = _scoring.FreeDaubPoints * ScoreMultiplier;
                Card.Mark(index);
                Score += points;
                _events.Publish(new CellMarked(index, points, false, Streak, isFreeDaub: true));
                marked++;
            }

            if (marked == 0) return 0;

            bool endsGame = ClaimNewPatterns();
            _events.Publish(new ScoreChanged(Score, Streak));
            if (UpdateObjective() || endsGame) Finish(blackout: Card.IsComplete);
            return marked;
        }

        int FindGoldenCandidate()
        {
            foreach (int index in UnmarkedCellsByLineProgress())
            {
                int number = Card.NumberAt(index);
                if (number != BingoCard.FreeNumber && !_calledNumbers.Contains(number)) return number;
            }
            return 0;
        }

        public bool CanQueueGoldenBall => State == SessionState.Running && !GoldenQueued && FindGoldenCandidate() != 0;

        /// <summary>
        /// Makes the next call a golden ball: a number on this card (from the line closest to completion) that pays
        /// <paramref name="scoreFactor"/> times when tapped live. Also reveals it, like Reveal Next.
        /// </summary>
        public bool QueueGoldenBall(int scoreFactor)
        {
            if (!CanQueueGoldenBall) return false;

            int number = FindGoldenCandidate();
            if (!_sequence.TryPrioritize(number)) return false;

            _goldenNumber = number;
            _goldenFactor = Math.Max(2, scoreFactor);
            var ball = Card.Variant.CreateBall(number);
            _revealedNext = ball;
            _events.Publish(new NextBallRevealed(ball, isGolden: true));
            return true;
        }

        /// <summary>Holds the ball countdown for a while (the round clock keeps running).</summary>
        public void FreezeCalls(float seconds)
        {
            if (State != SessionState.Running || seconds <= 0f) return;
            _freezeDuration = _freezeRemaining = seconds;
            _events.Publish(new FreezeChanged(true, seconds));
        }

        /// <summary>Arms a one-shot shield: the next wrong tap is free and keeps the streak.</summary>
        public void ActivateShield()
        {
            if (State != SessionState.Running || ShieldActive) return;
            ShieldActive = true;
            _events.Publish(new ShieldChanged(true));
        }

        /// <summary>Reveals the ball that will be called next.</summary>
        public BingoBall? RevealNext()
        {
            if (!CanRevealNext || !_sequence.TryPeek(out var ball)) return null;
            _revealedNext = ball;
            _events.Publish(new NextBallRevealed(ball));
            return ball;
        }

        void TickFreeze(float deltaTime)
        {
            _freezeRemaining -= deltaTime;
            if (_freezeRemaining > 0f) return;

            _freezeRemaining = 0f;
            _events.Publish(new FreezeChanged(false, 0f));
        }

        /// <summary>Live ball's cell if unmarked, else the first called-but-unmarked cell, else -1.</summary>
        public int FindAutoMarkCell()
        {
            if (State != SessionState.Running) return -1;

            if (CurrentBall.HasValue)
            {
                int live = Card.IndexOf(CurrentBall.Value.Number);
                if (live >= 0 && !Card.IsMarked(live)) return live;
            }
            for (int i = 0; i < Card.Size; i++)
                if (IsCalledAndUnmarked(i)) return i;
            return -1;
        }

        public MarkOutcome AutoMark()
        {
            int index = FindAutoMarkCell();
            return index < 0 ? MarkOutcome.Ignored : TryMark(index);
        }

        public bool HasCalledUnmarkedCells()
        {
            if (State != SessionState.Running) return false;
            for (int i = 0; i < Card.Size; i++)
                if (IsCalledAndUnmarked(i)) return true;
            return false;
        }

        public IReadOnlyList<int> FindCalledUnmarkedCells()
        {
            var cells = new List<int>();
            for (int i = 0; i < Card.Size; i++)
                if (IsCalledAndUnmarked(i)) cells.Add(i);
            return cells;
        }

        bool IsCalledAndUnmarked(int index) =>
            !Card.IsFree(index) && !Card.IsMarked(index) && _calledNumbers.Contains(Card.NumberAt(index));

        void TickMultiplier(float deltaTime)
        {
            if (ScoreMultiplier <= 1) return;

            _multiplierRemaining -= deltaTime;
            if (_multiplierRemaining > 0f) return;

            ScoreMultiplier = 1;
            _multiplierRemaining = 0f;
            _events.Publish(new MultiplierChanged(1, 0f));
        }
    }
}
