using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Presenters
{
    /// <summary>Maps game events to sound effects. Remove it and the game is silent; nothing else changes.</summary>
    public sealed class AudioPresenter : PresenterBase
    {
        // Matches the ball strip's motion: the new ball is in the air for about this long, then older balls hop along.
        public const float BallLandSeconds = 0.55f;
        const float FirstShiftSeconds = 0.12f;
        const float ShiftGapSeconds = 0.11f;
        const int ShiftTicks = 3;

        public AudioPresenter(IAudioService audio, IEventSubscriber events)
        {
            // A called ball: whoosh while it is thrown, a thump when it lands, a few light ticks as the older balls hop along.
            Track(events.Subscribe<BallCalled>(e =>
            {
                audio.Play(SfxId.BallThrow);
                audio.PlayDelayed(SfxId.BallCalled, BallLandSeconds);
                for (int i = 0; i < ShiftTicks; i++) audio.PlayDelayed(SfxId.BallShift, FirstShiftSeconds + i * ShiftGapSeconds);
                if (e.IsGolden) audio.PlayDelayed(SfxId.GoldenBall, BallLandSeconds);
            }));

            // A free daub marks several cells at once: each gets its own pop (one of three, picked at random).
            Track(events.Subscribe<CellMarked>(e => audio.Play(e.IsFreeDaub ? SfxId.FreeDaubPop : SfxId.CorrectMark)));
            Track(events.Subscribe<WrongMark>(_ => audio.Play(SfxId.WrongMark)));
            Track(events.Subscribe<BallMissed>(_ => audio.Play(SfxId.BallMissed)));
            Track(events.Subscribe<PatternCompleted>(_ => audio.Play(SfxId.PatternComplete)));
            Track(events.Subscribe<TimeWarning>(_ => audio.Play(SfxId.Tick)));
            Track(events.Subscribe<GameFinished>(e =>
            {
                if (e.TimeUp) audio.Play(SfxId.TimeUp);
            }));

            // Power-ups: the sound says what the power-up does.
            Track(events.Subscribe<PowerUpUsed>(e => PlayPowerUp(audio, e.Id)));
            Track(events.Subscribe<TimeAdded>(_ => audio.Play(SfxId.TimeBonus)));                  // clock chime
            Track(events.Subscribe<ShieldBlocked>(_ => audio.Play(SfxId.ShieldBlock)));
            Track(events.Subscribe<HintShown>(_ => audio.Play(SfxId.CompassPing)));                // sonar ping
            Track(events.Subscribe<MultiplierChanged>(e => { if (e.Factor > 1) audio.Play(SfxId.MultiplierOn); }));
            Track(events.Subscribe<FreezeChanged>(e => { if (!e.Frozen) audio.Play(SfxId.Thaw); }));   // drips when the ice melts
        }

        /// <summary>The sound for using a power-up. Those whose result has its own event (and sound) stay quiet here.</summary>
        static void PlayPowerUp(IAudioService audio, PowerUpId id)
        {
            switch (id)
            {
                case PowerUpId.Freeze: audio.Play(SfxId.Freeze); break;
                case PowerUpId.Shield: audio.Play(SfxId.ShieldUp); break;
                case PowerUpId.RevealNext: audio.Play(SfxId.Reveal); break;
                case PowerUpId.AutoMark: audio.Play(SfxId.AutoMark); break;
                case PowerUpId.GoldenBall: audio.Play(SfxId.PowerUp); break;
                case PowerUpId.FreeDaub:    // the pops come with each marked cell
                case PowerUpId.ExtraTime:   // the chime comes with TimeAdded
                case PowerUpId.Multiplier:  // the chord comes with MultiplierChanged
                case PowerUpId.Compass:     // the ping comes with HintShown
                    break;
                default: audio.Play(SfxId.PowerUp); break;
            }
        }
    }
}
