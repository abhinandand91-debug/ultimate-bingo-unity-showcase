using Bingo.App;
using Bingo.App.Presenters;
using Bingo.Core;
using Bingo.Core.Events;
using UnityEngine;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class AudioPresenterTests
    {
        // NUnit reuses one instance of this class for every test, so state is rebuilt in SetUp.
        EventBus _bus;
        FakeAudio _audio;
        AudioPresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _audio = new FakeAudio();
            _presenter = new AudioPresenter(_audio, _bus);
        }
        [TearDown] public void TearDown() => _presenter.Dispose();

        static readonly BingoBall Ball = BingoVariant.Standard75.CreateBall(7);

        [Test]
        public void GameEvents_MapToTheirSounds()
        {
            _bus.Publish(new CellMarked(0, 100, true, 1));
            _bus.Publish(new WrongMark(1, 25));
            _bus.Publish(new BallMissed(Ball));
            _bus.Publish(new ShieldBlocked(2));
            _bus.Publish(new TimeWarning(5));

            CollectionAssert.AreEqual(new[]
            {
                SfxId.CorrectMark, SfxId.WrongMark, SfxId.BallMissed, SfxId.ShieldBlock, SfxId.Tick
            }, _audio.Played);
        }

        [Test]
        public void ACalledBall_WhooshesIn_LandsWithAThump_AndTheOthersTickAlong()
        {
            _bus.Publish(new BallCalled(Ball, 1, 75));

            Assert.AreEqual(SfxId.BallThrow, _audio.Played[0], "the whoosh comes first, as the ball is thrown");
            Assert.AreEqual(AudioPresenter.BallLandSeconds, _audio.Delays[SfxId.BallCalled], 0.001f, "the landing waits for the throw to finish");
            CollectionAssert.Contains(_audio.Played, SfxId.BallShift);
            Assert.Less(_audio.Delays[SfxId.BallShift], AudioPresenter.BallLandSeconds, "the others hop along while it is in the air");
        }

        [TestCase(PowerUpId.Freeze, SfxId.Freeze)]
        [TestCase(PowerUpId.Shield, SfxId.ShieldUp)]
        [TestCase(PowerUpId.RevealNext, SfxId.Reveal)]
        [TestCase(PowerUpId.AutoMark, SfxId.AutoMark)]
        [TestCase(PowerUpId.GoldenBall, SfxId.PowerUp)]
        public void EachPowerUp_HasItsOwnSound(PowerUpId id, SfxId expected)
        {
            _bus.Publish(new PowerUpUsed(id));
            CollectionAssert.AreEqual(new[] { expected }, _audio.Played);
        }

        [TestCase(PowerUpId.FreeDaub)]
        [TestCase(PowerUpId.ExtraTime)]
        [TestCase(PowerUpId.Multiplier)]
        [TestCase(PowerUpId.Compass)]
        public void PowerUpsWhoseResultHasItsOwnSound_AreQuietWhenPressed(PowerUpId id)
        {
            _bus.Publish(new PowerUpUsed(id));
            Assert.IsEmpty(_audio.Played);
        }

        [Test]
        public void TheResultOfAPowerUp_PlaysItsSound()
        {
            _bus.Publish(new MultiplierChanged(4, 10f));
            _bus.Publish(new MultiplierChanged(1, 0f));      // the end of a multiplier is silent
            _bus.Publish(new HintShown(new[] { 1, 2 }, 3f));
            _bus.Publish(new FreezeChanged(true, 5f));       // starting a freeze is the button's sound
            _bus.Publish(new FreezeChanged(false, 0f));

            CollectionAssert.AreEqual(new[] { SfxId.MultiplierOn, SfxId.CompassPing, SfxId.Thaw }, _audio.Played);
        }

        [Test]
        public void FreeDaubCells_PopInsteadOfDinging()
        {
            _bus.Publish(new CellMarked(3, 0, false, 0, isFreeDaub: true));
            CollectionAssert.AreEqual(new[] { SfxId.FreeDaubPop }, _audio.Played);
        }

        [Test]
        public void GoldenBall_PlaysTheChime_AsItLands()
        {
            _bus.Publish(new BallCalled(Ball, 1, 75, isGolden: true));
            CollectionAssert.Contains(_audio.Played, SfxId.GoldenBall);
            Assert.AreEqual(AudioPresenter.BallLandSeconds, _audio.Delays[SfxId.GoldenBall], 0.001f);
        }

        [Test]
        public void ExtraTime_PlaysTheBonusSound()
        {
            _bus.Publish(new TimeAdded(15f, 40f));
            CollectionAssert.AreEqual(new[] { SfxId.TimeBonus }, _audio.Played);
        }

        [Test]
        public void TimeUp_PlaysTheBuzzer_ButANormalFinishDoesNot()
        {
            _bus.Publish(new GameFinished(100, 0, false, 10, timeUp: false));
            Assert.IsEmpty(_audio.Played);

            _bus.Publish(new GameFinished(100, 0, false, 10, timeUp: true));
            CollectionAssert.AreEqual(new[] { SfxId.TimeUp }, _audio.Played);
        }

        [Test]
        public void Muted_PlaysNothing()
        {
            _audio.Muted = true;
            _bus.Publish(new CellMarked(0, 100, true, 1));
            Assert.IsEmpty(_audio.Played);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            _presenter.Dispose();
            _bus.Publish(new CellMarked(0, 100, true, 1));
            Assert.IsEmpty(_audio.Played);
            _presenter = new AudioPresenter(_audio, _bus); // so TearDown has something to dispose
        }
    }
}
