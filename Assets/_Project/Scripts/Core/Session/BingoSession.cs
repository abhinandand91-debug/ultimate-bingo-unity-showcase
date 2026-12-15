using System;
using System.Collections.Generic;
using Bingo.Core.Events;

namespace Bingo.Core
{
    /// <summary>
    /// The game rules in one place. Knows nothing about Unity, UI or audio: it is driven by
    /// Tick/TryMark and reports everything through the event publisher.
    /// The class is split over three files:
    ///   BingoSession.cs           - the round itself: calling balls, marking cells, scoring, finishing
    ///   BingoSession.PowerUps.cs  - the hooks power-ups use to change a running round
    ///   BingoSession.Objective.cs - tracking the level goal and the "one away" cells
    /// </summary>
    public sealed partial class BingoSession : IBingoSession
    {
        readonly IBallSequence _sequence;
        readonly IReadOnlyList<IPatternEvaluator> _evaluators;
        readonly IScoringStrategy _scoring;
        readonly CallTimer _timer;
        readonly IEventPublisher _events;

        readonly List<BingoBall> _calledBalls = new List<BingoBall>();
        readonly HashSet<int> _calledNumbers = new HashSet<int>();
        readonly HashSet<string> _claimedPatterns = new HashSet<string>();

        public BingoCard Card { get; }
        public SessionState State { get; private set; } = SessionState.NotStarted;
        public int Score { get; private set; }
        public int Streak { get; private set; }
        public BingoBall? CurrentBall { get; private set; }
        public IReadOnlyList<BingoBall> CalledBalls => _calledBalls;
        public int PatternsCompleted => _claimedPatterns.Count;
        public int TotalBalls => _sequence.Total;
        public float TimeNormalized => _timer.Normalized;
        public float ElapsedSeconds { get; private set; }
        public int ScoreMultiplier { get; private set; } = 1;
        public float MultiplierRemaining01 => ScoreMultiplier > 1 && _multiplierDuration > 0f
            ? _multiplierRemaining / _multiplierDuration : 0f;

        float _multiplierRemaining, _multiplierDuration;
        int _lastWarningSecond = int.MaxValue;
        float _freezeRemaining, _freezeDuration;
        BingoBall? _revealedNext;

        float _bonusSeconds;
        int _goldenNumber, _goldenFactor = 1;
        readonly List<LineGeometry.Line> _lines;

        public bool IsCurrentGolden { get; private set; }
        public bool GoldenQueued => _goldenNumber != 0;

        public bool IsFrozen => _freezeRemaining > 0f;
        public float FreezeRemaining01 => IsFrozen && _freezeDuration > 0f ? _freezeRemaining / _freezeDuration : 0f;
        public bool ShieldActive { get; private set; }
        public bool NextRevealed => _revealedNext.HasValue;
        public bool CanRevealNext => State == SessionState.Running && !NextRevealed && _sequence.Remaining > 0;

        /// <summary>Round length in seconds; 0 means no limit (the game ends when the balls run out).</summary>
        public float TimeLimitSeconds { get; }
        public bool HasTimeLimit => TimeLimitSeconds > 0f;
        public float RemainingSeconds => HasTimeLimit ? Math.Max(0f, TimeLimitSeconds + _bonusSeconds - ElapsedSeconds) : 0f;
        public const int WarningSeconds = 10;

        public LevelObjective Objective { get; }
        public int ObjectiveCurrent { get; private set; }
        public int ObjectiveTarget { get; private set; }
        public bool ObjectiveMet { get; private set; }
        public IReadOnlyList<int> NearWinCells { get; private set; } = new int[0];

        public BingoSession(
            BingoCard card,
            IBallSequence sequence,
            IReadOnlyList<IPatternEvaluator> evaluators,
            IScoringStrategy scoring,
            CallTimer timer,
            IEventPublisher events,
            float timeLimitSeconds = 0f,
            LevelObjective? objective = null)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));
            Objective = objective ?? LevelObjective.Blackout;
            TimeLimitSeconds = Math.Max(0f, timeLimitSeconds);
            _lines = LineGeometry.Lines(card.Variant);
            _sequence = sequence ?? throw new ArgumentNullException(nameof(sequence));
            _evaluators = evaluators ?? throw new ArgumentNullException(nameof(evaluators));
            _scoring = scoring ?? throw new ArgumentNullException(nameof(scoring));
            _timer = timer ?? throw new ArgumentNullException(nameof(timer));
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public bool IsCalled(int number) => _calledNumbers.Contains(number);

        /// <summary>Begins the round: announces it and calls the first ball.</summary>
        public void Start()
        {
            if (State != SessionState.NotStarted) return;

            State = SessionState.Running;
            _events.Publish(new GameStarted(Card));
            _events.Publish(new ScoreChanged(Score, Streak));
            UpdateObjective();
            AdvanceBall();
        }

        /// <summary>Moves the round forward by one frame: clocks, time limit, then the next ball when its countdown ends.</summary>
        public void Tick(float deltaTime)
        {
            if (State != SessionState.Running) return;
            ElapsedSeconds += deltaTime;
            TickMultiplier(deltaTime);

            if (HasTimeLimit)
            {
                if (RemainingSeconds <= 0f)
                {
                    ElapsedSeconds = TimeLimitSeconds + _bonusSeconds;   // show exactly zero left
                    Finish(blackout: false, timeUp: true);
                    return;
                }
                PublishTimeWarning();
            }

            // While frozen the ball countdown stands still.
            if (IsFrozen) TickFreeze(deltaTime);
            else if (_timer.Tick(deltaTime)) AdvanceBall();
        }

        /// <summary>The player taps a cell. Returns what happened (see <see cref="MarkOutcome"/>).</summary>
        public MarkOutcome TryMark(int index)
        {
            if (State != SessionState.Running) return MarkOutcome.Ignored;
            if (index < 0 || index >= Card.Size || Card.IsMarked(index)) return MarkOutcome.Ignored;

            int number = Card.NumberAt(index);
            return _calledNumbers.Contains(number) ? AcceptMark(index, number) : RejectMark(index);
        }

        /// <summary>The tapped number has not been called yet: a shield absorbs it, otherwise points are lost.</summary>
        MarkOutcome RejectMark(int index)
        {
            if (ShieldActive)
            {
                ShieldActive = false;
                _events.Publish(new ShieldChanged(false));
                _events.Publish(new ShieldBlocked(index));
                return MarkOutcome.Shielded;
            }

            Score = Math.Max(0, Score - _scoring.WrongMarkPenalty);
            Streak = 0;
            _events.Publish(new WrongMark(index, _scoring.WrongMarkPenalty));
            _events.Publish(new ScoreChanged(Score, Streak));
            return MarkOutcome.Wrong;
        }

        /// <summary>The tapped number was called: score it, check for new patterns, and finish if the goal is reached.</summary>
        MarkOutcome AcceptMark(int index, int number)
        {
            // "Live" means it is the ball showing right now; that keeps the streak going and scores most.
            bool live = CurrentBall.HasValue && CurrentBall.Value.Number == number;
            Streak = live ? Streak + 1 : 0;

            int goldenFactor = live && IsCurrentGolden ? _goldenFactor : 1;
            int points = _scoring.ScoreCorrectMark(new MarkContext(live, _timer.Normalized, Streak)) * ScoreMultiplier * goldenFactor;
            Card.Mark(index);
            Score += points;
            _events.Publish(new CellMarked(index, points, live, Streak));

            bool endsGame = ClaimNewPatterns();
            _events.Publish(new ScoreChanged(Score, Streak));

            if (UpdateObjective() || endsGame) Finish(blackout: Card.IsComplete);
            return live ? MarkOutcome.Live : MarkOutcome.Late;
        }

        /// <summary>Calls the next ball. A ball that ran out unmarked breaks the streak.</summary>
        void AdvanceBall()
        {
            if (CurrentBall.HasValue && IsUnmarkedOnCard(CurrentBall.Value.Number))
            {
                Streak = 0;
                _events.Publish(new BallMissed(CurrentBall.Value));
                _events.Publish(new ScoreChanged(Score, Streak));
            }

            if (!_sequence.TryNext(out var ball))
            {
                Finish(blackout: false);   // every ball has been called
                return;
            }

            _revealedNext = null;
            IsCurrentGolden = _goldenNumber != 0 && ball.Number == _goldenNumber;
            if (!IsCurrentGolden) _goldenFactor = 1;
            _goldenNumber = 0;
            CurrentBall = ball;
            _calledBalls.Add(ball);
            _calledNumbers.Add(ball.Number);
            _timer.Reset();
            _events.Publish(new BallCalled(ball, _calledBalls.Count, _sequence.Total, IsCurrentGolden));
        }

        bool IsUnmarkedOnCard(int number)
        {
            int index = Card.IndexOf(number);
            return index >= 0 && !Card.IsMarked(index);
        }

        /// <summary>Pays every pattern that became complete since the last mark. Each pattern pays only once.</summary>
        /// <returns>True when a newly claimed pattern ends the game.</returns>
        bool ClaimNewPatterns()
        {
            bool endsGame = false;

            for (int e = 0; e < _evaluators.Count; e++)
            {
                foreach (var match in _evaluators[e].FindMatches(Card))
                {
                    if (!_claimedPatterns.Add(match.Id)) continue;

                    int points = _scoring.ScorePattern(match) * ScoreMultiplier;
                    Score += points;
                    _events.Publish(new PatternCompleted(match, points));
                    endsGame |= match.EndsGame;
                }
            }
            return endsGame;
        }

        /// <summary>Announces each of the last few seconds once, for the countdown sound and clock colour.</summary>
        void PublishTimeWarning()
        {
            int secondsLeft = (int)Math.Ceiling(RemainingSeconds);
            if (secondsLeft > WarningSeconds || secondsLeft >= _lastWarningSecond) return;

            _lastWarningSecond = secondsLeft;
            _events.Publish(new TimeWarning(secondsLeft));
        }

        /// <summary>Ends the round (once) and tells everyone how it went.</summary>
        void Finish(bool blackout, bool timeUp = false)
        {
            if (State == SessionState.Finished) return;

            State = SessionState.Finished;
            ClearNearWin();
            _events.Publish(new GameFinished(Score, PatternsCompleted, blackout, _calledBalls.Count, timeUp, ObjectiveMet));
        }
    }
}
