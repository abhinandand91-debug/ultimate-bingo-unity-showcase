using System.Linq;
using Bingo.App;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class FtueDirectorTests
    {
        EventBus _bus;
        IBingoSession _session;
        SpyFtueView _view;
        FtueDirector _director;
        GameConfig _config;
        PowerUpController _powerUps;
        bool _completed, _skipped;

        [SetUp]
        public void SetUp()
        {
            _completed = false;   // NUnit reuses one fixture object, so per-test flags must be reset here
            _skipped = false;
            _bus = new EventBus();
            _session = new ScriptedSessionFactory(_bus).Create();
            _view = new SpyFtueView();
            _config = ScriptableObject.CreateInstance<GameConfig>();

            var inventory = new PowerUpInventory(new MemoryInventoryStore());
            foreach (var id in FtueScenario.Loadout) inventory.Grant(id, 1);
            var loadout = new PowerUpLoadout(new MemoryLoadoutStore(), 5, FtueScenario.Loadout);
            _powerUps = new PowerUpFactory(_config, _bus, null, inventory, loadout).Create(_session);

            _director = new FtueDirector(FtueScript.Standard(), _session, _bus, _view);
            _director.Completed += () => _completed = true;
            _director.Skipped += () => _skipped = true;
            _session.Start();
            _director.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _director.Dispose();
            Object.DestroyImmediate(_config);
        }

        /// <summary>Plays the tutorial like a perfect player: does exactly what each step asks.</summary>
        void PlayToTheEnd()
        {
            for (int i = 0; i < 3000 && !_director.IsEnded; i++)
            {
                var step = _director.Current;
                switch (step.Advance)
                {
                    case FtueAdvance.Continue:
                        _view.PressContinue();
                        break;
                    case FtueAdvance.MarkNumber:
                        _session.TryMark(_session.Card.IndexOf(step.Number));
                        break;
                    case FtueAdvance.UsePowerUp:
                        _powerUps.TryUse(step.PowerUp);
                        break;
                }

                _director.Tick(0.1f);
                if (!_director.GameIsPaused && _session.State == SessionState.Running) _session.Tick(0.1f);
            }
        }

        [Test]
        public void TheFirstStepIsShownWithItsPosition()
        {
            Assert.AreEqual("Welcome to Bingo!", _view.Last.Title);
            Assert.AreEqual(1, _view.Last.Number);
            Assert.AreEqual(FtueScript.Standard().Count, _view.Last.Total);
            Assert.IsTrue(_view.Last.ShowContinue);
            Assert.IsTrue(_view.Last.Dim);
        }

        [Test]
        public void WhileThePlayerIsReading_TheGameIsPaused_AndNothingCanBeTapped()
        {
            Assert.IsTrue(_director.GameIsPaused);
            for (int i = 0; i < _session.Card.Size; i++) Assert.IsFalse(_director.CanTapCell(i));
            foreach (var id in FtueScenario.Loadout) Assert.IsFalse(_director.CanUsePowerUp(id));
        }

        [Test]
        public void ATapStep_AllowsOnlyTheTaughtNumber_AndAdvancesWhenItIsMarked()
        {
            DoStepsUntil(() => _director.Current.Advance == FtueAdvance.MarkNumber);

            Assert.AreEqual(37, _director.Current.Number);
            Assert.IsTrue(_director.GameIsPaused, "the ball ring must not run out while the player is taught to tap");

            int target = _session.Card.IndexOf(37);
            for (int i = 0; i < _session.Card.Size; i++) Assert.AreEqual(i == target, _director.CanTapCell(i), $"cell {i}");
            Assert.IsTrue(_view.Last.ShowHand);
            Assert.AreEqual(target, _view.Last.CellIndex);

            int before = _view.Shown.Count;
            _session.TryMark(target);
            Assert.Greater(_view.Shown.Count, before, "marking 37 must move to the next step");
            Assert.AreNotEqual(FtueAdvance.MarkNumber, _director.Current.Advance);
        }

        [Test]
        public void ContinueDoesNothing_OnAStepThatWaitsForTheGame()
        {
            DoStepsUntil(() => _director.Current.Advance == FtueAdvance.WaitForBall);
            int shown = _view.Shown.Count;

            _view.PressContinue();
            Assert.AreEqual(shown, _view.Shown.Count);
            Assert.IsFalse(_director.GameIsPaused, "while waiting for a ball the round runs");
            Assert.IsFalse(_view.Last.Dim, "a waiting step is only a hint: no dimming");
            Assert.IsFalse(_view.Last.ShowContinue);
        }

        /// <summary>Does what one step asks (or lets time pass for a waiting step).</summary>
        void DoStep()
        {
            var step = _director.Current;
            switch (step.Advance)
            {
                case FtueAdvance.Continue: _view.PressContinue(); break;
                case FtueAdvance.MarkNumber: _session.TryMark(_session.Card.IndexOf(step.Number)); break;
                case FtueAdvance.UsePowerUp: _powerUps.TryUse(step.PowerUp); break;
                default: _director.Tick(0.1f); _session.Tick(0.1f); break;   // waiting for a ball / some seconds
            }
        }

        /// <summary>Keeps doing steps until the condition holds. Fails (instead of hanging) if it never does.</summary>
        void DoStepsUntil(System.Func<bool> reached)
        {
            for (int i = 0; i < 2000; i++)
            {
                if (_director.IsEnded || reached()) return;
                DoStep();
            }
            Assert.Fail("the tutorial never reached the expected step");
        }

        [Test]
        public void WaitingForABall_AdvancesWhenThatBallIsCalled()
        {
            DoStepsUntil(() => _director.Current.Advance == FtueAdvance.WaitForBall);
            Assert.AreEqual(12, _director.Current.Number);

            for (int i = 0; i < 100 && _director.Current.Advance == FtueAdvance.WaitForBall; i++) _session.Tick(0.1f);
            Assert.AreEqual(12, _session.CurrentBall.Value.Number);
            Assert.AreEqual("Not on your card", _view.Last.Title);
        }

        [Test]
        public void ThePowerUpStep_AllowsOnlyThatPowerUp()
        {
            DoStepsUntil(() => _director.Current.Advance == FtueAdvance.UsePowerUp);

            Assert.AreEqual(PowerUpId.Freeze, _director.Current.PowerUp);
            Assert.IsTrue(_director.CanUsePowerUp(PowerUpId.Freeze));
            Assert.IsFalse(_director.CanUsePowerUp(PowerUpId.Shield));
            Assert.AreEqual(FtueTarget.PowerUpButton, _view.Last.Target);
            Assert.AreEqual(PowerUpId.Freeze, _view.Last.PowerUp);
        }

        [Test]
        public void ATimedStep_FinishesAfterItsSeconds_NotBefore()
        {
            DoStepsUntil(() => _director.Current.Advance == FtueAdvance.WaitSeconds);

            int shown = _view.Shown.Count;
            _director.Tick(1f);
            Assert.AreEqual(shown, _view.Shown.Count);
            _director.Tick(2.1f);
            Assert.Greater(_view.Shown.Count, shown);
        }

        [Test]
        public void ThePowerUpGuide_ListsThreePowerUpsPerPage_WithNames()
        {
            DoStepsUntil(() => _director.Current.ListedPowerUps != null);

            Assert.AreEqual(3, _view.Last.PowerUpRows.Count);
            Assert.AreEqual("Auto Mark", _view.Last.PowerUpRows[0].Name);
            Assert.IsNotEmpty(_view.Last.PowerUpRows[0].Description);
        }

        [Test]
        public void APerfectPlayer_CompletesTheWholeTutorial_AndWinsTheRound()
        {
            PlayToTheEnd();

            Assert.IsTrue(_completed, "the tutorial never completed");
            Assert.IsFalse(_skipped);
            Assert.IsTrue(_director.IsEnded);
            Assert.AreEqual(SessionState.Finished, _session.State);
            Assert.IsTrue(_session.ObjectiveMet, "the player must finish the line during the lesson");
            Assert.AreEqual("LET'S PLAY", _view.Shown.Last().ContinueLabel);
            Assert.Greater(_view.HideCalls, 0, "the overlay must be hidden at the end");
        }

        [Test]
        public void EveryStepIsShownInOrder_WithoutSkippingAny()
        {
            PlayToTheEnd();
            var numbers = _view.Shown.Select(s => s.Number).ToList();
            CollectionAssert.AreEqual(Enumerable.Range(1, FtueScript.Standard().Count), numbers);
        }

        [Test]
        public void Skip_EndsTheTutorialAtOnce_AndOpensEverything()
        {
            _view.PressSkip();

            Assert.IsTrue(_skipped);
            Assert.IsFalse(_completed);
            Assert.IsTrue(_director.IsEnded);
            Assert.IsFalse(_director.GameIsPaused);
        }

        [Test]
        public void ASkipAfterTheEnd_DoesNothing()
        {
            PlayToTheEnd();
            _skipped = false;
            _view.PressSkip();
            Assert.IsFalse(_skipped);
        }
    }
}
