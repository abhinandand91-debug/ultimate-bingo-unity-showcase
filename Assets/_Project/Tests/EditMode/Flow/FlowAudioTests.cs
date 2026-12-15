using System;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using UnityEngine;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class FlowAudioTests
    {
        sealed class StubScreens : IScreenService { public void ShowOnly(params ScreenId[] screens) { } }
        sealed class StubSwitcher : IStateSwitcher
        {
            public void Change<TState>() where TState : class, IGameState { }
            public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload> { }
        }
        sealed class StubProgress : IProgressService
        {
            public int HighScore => 0;
            public int GamesPlayed => 0;
            public bool RecordGame(int score) => false;
            public int UnlockedLevelCount => 1;
            public int StarsFor(int levelIndex) => 0;
            public void RecordLevel(int levelIndex, int stars) { }
        }
        sealed class StubMenu : IMenuView
        {
            public event Action PlayClicked;
            public event Action SoundToggled;
            public event Action TutorialClicked { add { } remove { } }
            public event Action ShopClicked { add { } remove { } }
            public void SetHighScore(int highScore) { }
            public void SetSoundOn(bool soundOn) { }
            public void ToggleSound() => SoundToggled?.Invoke();
        }
        [Test]
        public void EnteringTheMenu_StartsTheMusic()
        {
            var audio = new FakeAudio();
            var state = new MenuState(new StubMenu(), new StubScreens(), new StubProgress(), audio, new StubSwitcher());

            state.Enter();
            CollectionAssert.AreEqual(new[] { MusicId.Menu }, audio.Music);
            state.Exit();
        }

        [Test]
        public void SoundToggle_FlipsMuted_AndClicks()
        {
            var audio = new FakeAudio();
            var menu = new StubMenu();
            var state = new MenuState(menu, new StubScreens(), new StubProgress(), audio, new StubSwitcher());
            state.Enter();

            menu.ToggleSound();
            Assert.IsTrue(audio.Muted);
            menu.ToggleSound();
            Assert.IsFalse(audio.Muted);
            state.Exit();
        }

        [TestCase(0, SfxId.Lose)]
        [TestCase(1, SfxId.Win)]
        [TestCase(3, SfxId.Win)]
        public void ResultScreen_PlaysWinOrLoseJingle_ByStars(int stars, SfxId expected)
        {
            var audio = new FakeAudio();
            var state = new ResultState(new NullDialogService(), new StubScreens(), audio, new StubSwitcher());

            state.Enter(new GameResult(100, 100, false, 0, false, true, 5, stars));
            CollectionAssert.AreEqual(new[] { expected }, audio.Played);
            state.Exit();
        }
    }
}
