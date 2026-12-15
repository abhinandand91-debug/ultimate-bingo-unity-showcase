using System;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    /// <summary>The PlaySwip version: games follow one another with a fixed, fully stocked set of power-ups.</summary>
    public class ContinuousPlayTests
    {
        static readonly PowerUpId[] Set = { PowerUpId.Freeze, PowerUpId.Shield, PowerUpId.FreeDaub };

        [Test]
        public void Inventory_StartsFull_AndEveryNewGameRefillsIt()
        {
            var inventory = new ContinuousInventory(Set, 3);
            foreach (var id in Set) Assert.AreEqual(3, inventory.CountOf(id));

            Assert.IsTrue(inventory.TryConsume(PowerUpId.Freeze));
            Assert.IsTrue(inventory.TryConsume(PowerUpId.Freeze));
            Assert.AreEqual(1, inventory.CountOf(PowerUpId.Freeze));

            inventory.Refill();
            foreach (var id in Set) Assert.AreEqual(3, inventory.CountOf(id), "a new game starts with the full set again");
        }

        [Test]
        public void Inventory_NeverGoesBelowZero_AndAnnouncesChanges()
        {
            var inventory = new ContinuousInventory(new[] { PowerUpId.Shield }, 1);
            var changes = 0;
            inventory.Changed += (id, count) => changes++;

            Assert.IsTrue(inventory.TryConsume(PowerUpId.Shield));
            Assert.IsFalse(inventory.TryConsume(PowerUpId.Shield), "nothing left to spend");
            Assert.AreEqual(0, inventory.CountOf(PowerUpId.Shield));
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void Inventory_OnlyStocksTheFixedSet()
        {
            var inventory = new ContinuousInventory(Set, 3);
            Assert.AreEqual(0, inventory.CountOf(PowerUpId.Compass));
        }

        sealed class SpyDialogs : IDialogService
        {
            public bool MenuOffered, PlayAgainOffered, NextOffered;
            public void ShowPause(Action onResume, Action onQuit) { }
            public void ShowResult(GameResult result, Action onPlayAgain, Action onMenu, Action onNext = null)
            {
                PlayAgainOffered = onPlayAgain != null;
                MenuOffered = onMenu != null;
                NextOffered = onNext != null;
            }
            public void Confirm(string title, string message, Action<bool> onAnswered) { }
            public void CloseAll() { }
        }

        static GameResult SomeResult() => new GameResult(100, 100, false, 1, false, true, 10, 1);

        [Test]
        public void Result_OffersOnlyPlayAgain_InContinuousPlay()
        {
            var dialogs = new SpyDialogs();
            var result = new ResultState(dialogs, null, null, new GameStateMachine(), null, continuous: true);
            result.Enter(SomeResult());

            Assert.IsTrue(dialogs.PlayAgainOffered);
            Assert.IsFalse(dialogs.MenuOffered);
            Assert.IsFalse(dialogs.NextOffered);
        }

        [Test]
        public void Result_StillOffersTheMenu_InTheClassicGame()
        {
            var dialogs = new SpyDialogs();
            new ResultState(dialogs, null, null, new GameStateMachine()).Enter(SomeResult());
            Assert.IsTrue(dialogs.MenuOffered);
        }

        [Test]
        public void PlayState_RestocksBeforeEveryGame()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.roundSeconds = 4f;
            config.randomSeed = 7;
            var bus = new EventBus();
            var machine = new GameStateMachine();
            int restocks = 0;
            var progress = new StubProgress();

            machine.Register(new PlayState(new GameSessionFactory(config, bus), new PowerUpFactory(config, bus), GameplayViews.Headless(),
                null, progress, null, null, bus, new TickRunner(), machine, config, prepareRound: () => restocks++));

            machine.Change<PlayState>();
            machine.Change<PlayState>();
            machine.Change<PlayState>();
            machine.Exit();
            UnityEngine.Object.DestroyImmediate(config);

            Assert.AreEqual(3, restocks, "every game starts with a restock");
        }

        sealed class StubProgress : IProgressService
        {
            public int HighScore => 0;
            public int GamesPlayed => 0;
            public int UnlockedLevelCount => 1;
            public int StarsFor(int levelIndex) => 0;
            public void RecordLevel(int levelIndex, int stars) { }
            public bool RecordGame(int score) => false;
        }
    }
}
