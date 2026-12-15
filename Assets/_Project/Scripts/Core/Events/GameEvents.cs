using System.Collections.Generic;

namespace Bingo.Core.Events
{
    /// <summary>The round began.</summary>
    public readonly struct GameStarted
    {
        public BingoCard Card { get; }
        public GameStarted(BingoCard card) { Card = card; }
    }

    /// <summary>A new ball was called.</summary>
    public readonly struct BallCalled
    {
        public BingoBall Ball { get; }
        public int CalledCount { get; }
        public int TotalBalls { get; }
        public bool IsGolden { get; }
        public BallCalled(BingoBall ball, int calledCount, int totalBalls, bool isGolden = false)
        {
            IsGolden = isGolden;
            Ball = ball;
            CalledCount = calledCount;
            TotalBalls = totalBalls;
        }
    }

    /// <summary>The live ball expired while its number was still unmarked on the card.</summary>
    public readonly struct BallMissed
    {
        public BingoBall Ball { get; }
        public BallMissed(BingoBall ball) { Ball = ball; }
    }

    /// <summary>A cell was marked (by a tap, a power-up or a free daub).</summary>
    public readonly struct CellMarked
    {
        public int Index { get; }
        public int Points { get; }
        public bool WasLiveBall { get; }
        public int Streak { get; }
        /// <summary>True when a Free Daub marked the cell (no tap, no call needed).</summary>
        public bool IsFreeDaub { get; }
        public CellMarked(int index, int points, bool wasLiveBall, int streak, bool isFreeDaub = false)
        {
            IsFreeDaub = isFreeDaub;
            Index = index;
            Points = points;
            WasLiveBall = wasLiveBall;
            Streak = streak;
        }
    }

    /// <summary>The player tapped a number that has not been called.</summary>
    public readonly struct WrongMark
    {
        public int Index { get; }
        public int Penalty { get; }
        public WrongMark(int index, int penalty) { Index = index; Penalty = penalty; }
    }

    /// <summary>A pattern (line or full card) was completed.</summary>
    public readonly struct PatternCompleted
    {
        public PatternMatch Match { get; }
        public int Points { get; }
        public PatternCompleted(PatternMatch match, int points) { Match = match; Points = points; }
    }

    /// <summary>The score or streak changed.</summary>
    public readonly struct ScoreChanged
    {
        public int Score { get; }
        public int Streak { get; }
        public ScoreChanged(int score, int streak) { Score = score; Streak = streak; }
    }

    /// <summary>The round ended (goal met, time up, or balls ran out).</summary>
    public readonly struct GameFinished
    {
        public int Score { get; }
        public int PatternsCompleted { get; }
        public bool Blackout { get; }
        public int BallsCalled { get; }
        public bool TimeUp { get; }
        /// <summary>The level's objective was reached (always true for a blackout in free play).</summary>
        public bool ObjectiveMet { get; }
        public GameFinished(int score, int patternsCompleted, bool blackout, int ballsCalled, bool timeUp = false, bool objectiveMet = false)
        {
            ObjectiveMet = objectiveMet;
            TimeUp = timeUp;
            Score = score;
            PatternsCompleted = patternsCompleted;
            Blackout = blackout;
            BallsCalled = ballsCalled;
        }
    }

    /// <summary>Progress towards the level objective changed (published once at the start and after each change).</summary>
    public readonly struct ObjectiveProgressed
    {
        public int Current { get; }
        public int Target { get; }
        public bool Met { get; }
        public ObjectiveProgressed(int current, int target, bool met) { Current = current; Target = target; Met = met; }
    }

    /// <summary>The cells that would complete a line / the goal right now changed (empty when none).</summary>
    public readonly struct NearWinChanged
    {
        public IReadOnlyList<int> Cells { get; }
        public NearWinChanged(IReadOnlyList<int> cells) { Cells = cells; }
    }

    /// <summary>A power-up was tapped but could not be used.</summary>
    public readonly struct PowerUpDenied
    {
        public PowerUpId Id { get; }
        /// <summary>True when the player owns no charges of it (as opposed to a cooldown or nothing to affect).</summary>
        public bool OutOfCharges { get; }
        public PowerUpDenied(PowerUpId id, bool outOfCharges) { Id = id; OutOfCharges = outOfCharges; }
    }

    /// <summary>A power-up was used successfully.</summary>
    public readonly struct PowerUpUsed
    {
        public PowerUpId Id { get; }
        public PowerUpUsed(PowerUpId id) { Id = id; }
    }

    /// <summary>The score multiplier started or ended.</summary>
    public readonly struct MultiplierChanged
    {
        public int Factor { get; }
        public float DurationSeconds { get; }
        public MultiplierChanged(int factor, float durationSeconds) { Factor = factor; DurationSeconds = durationSeconds; }
    }

    /// <summary>The compass power-up wants these cells highlighted for a moment.</summary>
    public readonly struct HintShown
    {
        public IReadOnlyList<int> Cells { get; }
        public float Seconds { get; }
        public HintShown(IReadOnlyList<int> cells, float seconds) { Cells = cells; Seconds = seconds; }
    }

    /// <summary>Published once per whole second while the round clock is in its final countdown.</summary>
    public readonly struct TimeWarning
    {
        public int SecondsLeft { get; }
        public TimeWarning(int secondsLeft) { SecondsLeft = secondsLeft; }
    }

    /// <summary>The ball calls were frozen or unfrozen.</summary>
    public readonly struct FreezeChanged
    {
        public bool Frozen { get; }
        public float Seconds { get; }
        public FreezeChanged(bool frozen, float seconds) { Frozen = frozen; Seconds = seconds; }
    }

    /// <summary>The shield turned on or off.</summary>
    public readonly struct ShieldChanged
    {
        public bool Active { get; }
        public ShieldChanged(bool active) { Active = active; }
    }

    /// <summary>A wrong tap was absorbed by the shield (no penalty, streak kept).</summary>
    public readonly struct ShieldBlocked
    {
        public int Index { get; }
        public ShieldBlocked(int index) { Index = index; }
    }

    /// <summary>The next ball was revealed before being called.</summary>
    public readonly struct NextBallRevealed
    {
        public BingoBall Ball { get; }
        public bool IsGolden { get; }
        public NextBallRevealed(BingoBall ball, bool isGolden = false) { Ball = ball; IsGolden = isGolden; }
    }

    /// <summary>Extra seconds were added to the round clock.</summary>
    public readonly struct TimeAdded
    {
        public float Seconds { get; }
        public float RemainingSeconds { get; }
        public TimeAdded(float seconds, float remainingSeconds) { Seconds = seconds; RemainingSeconds = remainingSeconds; }
    }
}
