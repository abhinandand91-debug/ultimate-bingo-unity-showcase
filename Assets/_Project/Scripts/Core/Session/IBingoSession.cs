using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>
    /// What the rest of the game (power-ups, presenters, game flow) may know about a running round.
    /// The local rules engine implements it today; a scripted (FTUE) or remote (server-authoritative)
    /// session can be swapped in without touching any UI or flow code.
    /// </summary>
    public interface IBingoSession
    {
        BingoCard Card { get; }
        SessionState State { get; }
        int Score { get; }
        int Streak { get; }
        BingoBall? CurrentBall { get; }
        IReadOnlyList<BingoBall> CalledBalls { get; }
        int PatternsCompleted { get; }
        int TotalBalls { get; }
        float TimeNormalized { get; }
        float ElapsedSeconds { get; }
        int ScoreMultiplier { get; }
        float MultiplierRemaining01 { get; }
        bool IsCurrentGolden { get; }
        bool GoldenQueued { get; }
        bool IsFrozen { get; }
        float FreezeRemaining01 { get; }
        bool ShieldActive { get; }
        bool NextRevealed { get; }
        bool CanRevealNext { get; }
        float TimeLimitSeconds { get; }
        bool HasTimeLimit { get; }
        float RemainingSeconds { get; }
        bool CanAddTime { get; }
        bool CanFreeDaub { get; }
        bool CanQueueGoldenBall { get; }
        LevelObjective Objective { get; }
        int ObjectiveCurrent { get; }
        int ObjectiveTarget { get; }
        bool ObjectiveMet { get; }
        /// <summary>Cells that would complete a line (or the goal) if marked now.</summary>
        IReadOnlyList<int> NearWinCells { get; }

        bool IsCalled(int number);
        void Start();
        void Tick(float deltaTime);
        MarkOutcome TryMark(int index);
        void ActivateMultiplier(int factor, float seconds);
        void AddTime(float seconds);
        int FreeDaub(int count);
        bool QueueGoldenBall(int scoreFactor);
        void FreezeCalls(float seconds);
        void ActivateShield();
        BingoBall? RevealNext();
        int FindAutoMarkCell();
        MarkOutcome AutoMark();
        bool HasCalledUnmarkedCells();
        IReadOnlyList<int> FindCalledUnmarkedCells();
    }
}
