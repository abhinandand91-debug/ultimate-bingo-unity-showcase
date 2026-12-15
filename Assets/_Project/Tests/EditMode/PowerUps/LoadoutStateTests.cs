using System.Linq;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class LoadoutStateTests
    {
        sealed class SpyView : ILoadoutView
        {
            public event System.Action<PowerUpId> ToggleClicked;
            public event System.Action StartClicked;
            public event System.Action BackClicked;
            public LoadoutScreenInfo Shown;
            public string Message;
            public void Show(LoadoutScreenInfo info) => Shown = info;
            public void ShowMessage(string message) => Message = message;
            public void Toggle(PowerUpId id) => ToggleClicked?.Invoke(id);
            public void Start() => StartClicked?.Invoke();
            public void Back() => BackClicked?.Invoke();
            public LoadoutTileInfo Tile(PowerUpId id) => Shown.Tiles.First(t => t.Id == id);
        }

        sealed class Switcher : IStateSwitcher
        {
            public string Last;
            public void Change<TState>() where TState : class, IGameState => Last = typeof(TState).Name;
            public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload> => Last = typeof(TState).Name;
        }

        LevelCatalog _catalog;
        SpyView _view;
        Switcher _switcher;
        PowerUpInventory _inventory;
        PowerUpLoadout _loadout;
        LoadoutState _state;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _catalog.Levels = new[] { new LevelDefinition { title = "Corners", objective = ObjectiveKind.Corners, roundSeconds = 100f } };
            var levels = new LevelContext(_catalog);
            _inventory = new PowerUpInventory(new MemoryInventoryStore());
            _inventory.Grant(PowerUpId.Freeze, 2);
            _inventory.Grant(PowerUpId.Shield, 1);
            _inventory.Grant(PowerUpId.GoldenBall, 1);
            _inventory.Grant(PowerUpId.FreeDaub, 1);
            _loadout = new PowerUpLoadout(new MemoryLoadoutStore(), 2);
            _view = new SpyView();
            _switcher = new Switcher();
            _state = new LoadoutState(_view, _loadout, _inventory, levels, null, null, _switcher);
            _state.Enter();
        }

        [TearDown]
        public void TearDown()
        {
            _state.Exit();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void ShowsEveryPowerUp_WithOwnedCountsAndTheLevelGoal()
        {
            Assert.AreEqual(9, _view.Shown.Tiles.Count);
            Assert.AreEqual(2, _view.Tile(PowerUpId.Freeze).Owned);
            Assert.AreEqual(0, _view.Tile(PowerUpId.Compass).Owned);
            StringAssert.Contains("Corners", _view.Shown.Title);
            StringAssert.Contains("corners", _view.Shown.Goal);
            StringAssert.Contains("100s", _view.Shown.Goal);
            Assert.AreEqual(2, _view.Shown.MaxSlots);
        }

        [Test]
        public void TheLevelsRecommendedPowerUps_AreFlagged()
        {
            Assert.IsTrue(_view.Tile(PowerUpId.GoldenBall).Recommended, "corners levels favour golden ball");
            Assert.IsTrue(_view.Tile(PowerUpId.FreeDaub).Recommended);
            Assert.IsFalse(_view.Tile(PowerUpId.Shield).Recommended);
        }

        [Test]
        public void TappingAnOwnedPowerUp_EquipsIt_AndTappingAgainRemovesIt()
        {
            _view.Toggle(PowerUpId.Freeze);
            Assert.IsTrue(_loadout.IsEquipped(PowerUpId.Freeze));
            Assert.IsTrue(_view.Tile(PowerUpId.Freeze).Equipped);
            Assert.AreEqual(1, _view.Shown.EquippedCount);

            _view.Toggle(PowerUpId.Freeze);
            Assert.IsFalse(_loadout.IsEquipped(PowerUpId.Freeze));
        }

        [Test]
        public void APowerUpYouDoNotOwn_CannotBeEquipped_AndTheyAreTold()
        {
            _view.Toggle(PowerUpId.Compass);
            Assert.IsFalse(_loadout.IsEquipped(PowerUpId.Compass));
            StringAssert.Contains("Compass", _view.Message);
        }

        [Test]
        public void WhenTheSlotsAreFull_AnotherOneIsRefused_UntilYouSwapOne()
        {
            _view.Toggle(PowerUpId.Freeze);
            _view.Toggle(PowerUpId.Shield);
            _view.Message = null;

            _view.Toggle(PowerUpId.GoldenBall);
            Assert.IsFalse(_loadout.IsEquipped(PowerUpId.GoldenBall));
            StringAssert.Contains("2", _view.Message);

            _view.Toggle(PowerUpId.Shield);              // swap out
            _view.Toggle(PowerUpId.GoldenBall);
            Assert.IsTrue(_loadout.IsEquipped(PowerUpId.GoldenBall));
        }

        [Test]
        public void StartBeginsTheRound_AndBackReturnsToLevelSelect()
        {
            _view.Start();
            Assert.AreEqual(nameof(PlayState), _switcher.Last);
            _view.Back();
            Assert.AreEqual(nameof(LevelSelectState), _switcher.Last);
        }

        [Test]
        public void TheRoundUsesTheChosenPowerUps_InTheChosenOrder()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                _view.Toggle(PowerUpId.Shield);
                _view.Toggle(PowerUpId.Freeze);

                var factory = new PowerUpFactory(config, new EventBus(), null, _inventory, _loadout);
                CollectionAssert.AreEqual(new[] { PowerUpId.Shield, PowerUpId.Freeze }, factory.EquippedSettings().Select(s => s.id).ToArray());
            }
            finally { Object.DestroyImmediate(config); }
        }
    }
}
