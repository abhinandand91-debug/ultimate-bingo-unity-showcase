using System.Collections.Generic;
using System.Linq;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class LevelSelectStateTests
    {
        sealed class SpyView : ILevelSelectView
        {
            public event System.Action<int> LevelChosen;
            public event System.Action BackClicked;
            public IReadOnlyList<LevelCardInfo> Shown;
            public void Show(IReadOnlyList<LevelCardInfo> levels) => Shown = levels;
            public void Choose(int i) => LevelChosen?.Invoke(i);
            public void Back() => BackClicked?.Invoke();
        }

        sealed class Switcher : IStateSwitcher
        {
            public string Last;
            public void Change<TState>() where TState : class, IGameState => Last = typeof(TState).Name;
            public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload> => Last = typeof(TState).Name;
        }

        sealed class Progress : IProgressService
        {
            public int Unlocked = 1;
            public int HighScore => 0;
            public int GamesPlayed => 0;
            public int UnlockedLevelCount => Unlocked;
            public int StarsFor(int levelIndex) => levelIndex == 0 ? 2 : 0;
            public void RecordLevel(int levelIndex, int stars) { }
            public bool RecordGame(int score) => false;
        }

        LevelCatalog _catalog;
        LevelContext _context;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _catalog.Levels = new[] { new LevelDefinition { title = "A" }, new LevelDefinition { title = "B" }, new LevelDefinition { title = "C" } };
            _context = new LevelContext(_catalog);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_catalog);

        [Test]
        public void ShowsEveryLevel_WithStarsAndLocks()
        {
            var view = new SpyView();
            var state = new LevelSelectState(view, _context, new Progress(), null, null, new Switcher());
            state.Enter();

            Assert.AreEqual(3, view.Shown.Count);
            Assert.IsTrue(view.Shown[0].Unlocked);
            Assert.AreEqual(2, view.Shown[0].Stars);
            Assert.IsFalse(view.Shown[1].Unlocked);
            state.Exit();
        }

        [Test]
        public void ChoosingAnUnlockedLevel_StartsIt_AndALockedOneDoesNothing()
        {
            var view = new SpyView();
            var switcher = new Switcher();
            var state = new LevelSelectState(view, _context, new Progress { Unlocked = 2 }, null, null, switcher);
            state.Enter();

            view.Choose(2);
            Assert.IsNull(switcher.Last, "level 3 is locked");

            view.Choose(1);
            Assert.AreEqual(nameof(PlayState), switcher.Last);
            Assert.AreEqual(1, _context.CurrentIndex);
            state.Exit();
        }

        [Test]
        public void Back_ReturnsToTheMenu()
        {
            var view = new SpyView();
            var switcher = new Switcher();
            new LevelSelectState(view, _context, new Progress(), null, null, switcher).Enter();
            view.Back();
            Assert.AreEqual(nameof(MenuState), switcher.Last);
        }

        [Test]
        public void LevelContext_ClampsAndReportsNext()
        {
            _context.Select(99);
            Assert.AreEqual(2, _context.CurrentIndex);
            Assert.IsFalse(_context.HasNext);
            _context.Select(0);
            Assert.IsTrue(_context.HasNext);
            Assert.AreEqual("A", _context.Current.title);
        }
    }
}
