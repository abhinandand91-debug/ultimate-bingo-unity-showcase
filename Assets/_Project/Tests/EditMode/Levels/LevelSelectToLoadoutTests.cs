using System.Collections.Generic;
using System.Linq;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class LevelSelectToLoadoutTests
    {
        sealed class SpyLevels : ILevelSelectView
        {
            public event System.Action<int> LevelChosen;
            public event System.Action BackClicked { add { } remove { } }
            public void Show(IReadOnlyList<LevelCardInfo> levels) { }
            public void Choose(int i) => LevelChosen?.Invoke(i);
        }

        sealed class Switcher : IStateSwitcher
        {
            public string Last;
            public void Change<TState>() where TState : class, IGameState => Last = typeof(TState).Name;
            public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload> => Last = typeof(TState).Name;
        }

        sealed class Progress : IProgressService
        {
            public int HighScore => 0;
            public int GamesPlayed => 0;
            public int UnlockedLevelCount => 5;
            public int StarsFor(int levelIndex) => 0;
            public void RecordLevel(int levelIndex, int stars) { }
            public bool RecordGame(int score) => false;
        }

        [Test]
        public void ChoosingALevel_OpensTheLoadout_WhenOneExists_OtherwiseStartsAtOnce()
        {
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.Levels = new[] { new LevelDefinition(), new LevelDefinition() };
            try
            {
                var view = new SpyLevels();
                var switcher = new Switcher();
                var withLoadout = new LevelSelectState(view, new LevelContext(catalog), new Progress(), null, null, switcher,
                    new PowerUpLoadout(new MemoryLoadoutStore(), 3));
                withLoadout.Enter();
                view.Choose(0);
                Assert.AreEqual(nameof(LoadoutState), switcher.Last);
                withLoadout.Exit();

                var without = new LevelSelectState(view, new LevelContext(catalog), new Progress(), null, null, switcher);
                without.Enter();
                view.Choose(1);
                Assert.AreEqual(nameof(PlayState), switcher.Last);
                without.Exit();
            }
            finally { Object.DestroyImmediate(catalog); }
        }
    }
}
