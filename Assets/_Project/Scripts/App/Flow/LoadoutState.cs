using System;
using System.Collections.Generic;
using Bingo.App.Views;
using Bingo.Core;

namespace Bingo.App.Flow
{
    /// <summary>Between choosing a level and starting it: pick which power-ups to bring.</summary>
    public sealed class LoadoutState : IGameState
    {
        readonly ILoadoutView _view;
        readonly ILoadout _loadout;
        readonly IPowerUpInventory _inventory;
        readonly ILevelContext _levels;
        readonly IScreenService _screens;
        readonly IAudioService _audio;
        readonly IStateSwitcher _switcher;
        readonly IAnalyticsService _analytics;

        public LoadoutState(ILoadoutView view, ILoadout loadout, IPowerUpInventory inventory, ILevelContext levels,
            IScreenService screens, IAudioService audio, IStateSwitcher switcher, IAnalyticsService analytics = null)
        {
            _analytics = analytics ?? new NullAnalyticsService();
            _view = view ?? new NullLoadoutView();
            _loadout = loadout;
            _inventory = inventory;
            _levels = levels;
            _screens = screens ?? new NullScreenService();
            _audio = audio ?? new NullAudioService();
            _switcher = switcher;
        }

        public void Enter()
        {
            Refresh();
            _screens.ShowOnly(ScreenId.Loadout);
            _view.ToggleClicked += OnToggle;
            _view.StartClicked += OnStart;
            _view.BackClicked += OnBack;
        }

        public void Exit()
        {
            _view.ToggleClicked -= OnToggle;
            _view.StartClicked -= OnStart;
            _view.BackClicked -= OnBack;
        }

        void Refresh()
        {
            var level = _levels?.Current;
            var advice = level != null ? LevelAdvice.Recommended(level.objective) : new PowerUpId[0];

            var tiles = new List<LoadoutTileInfo>();
            foreach (PowerUpId id in Enum.GetValues(typeof(PowerUpId)))
                tiles.Add(new LoadoutTileInfo(id, PowerUpNames.Display(id), PowerUpNames.Description(id),
                    _inventory.CountOf(id), _loadout.IsEquipped(id), Array.IndexOf(advice, id) >= 0));

            string title = level == null ? "Free play" : $"Level {_levels.CurrentIndex + 1}: {level.title}";
            string goal = level == null ? "" : $"{ObjectiveText.Full(level.Objective)}  \u2022  {(int)level.roundSeconds}s";
            _view.Show(new LoadoutScreenInfo(title, goal, _loadout.Equipped.Count, _loadout.MaxSlots, tiles));
        }

        void OnToggle(PowerUpId id)
        {
            if (_loadout.IsEquipped(id))
            {
                _loadout.Unequip(id);
                _audio.Play(SfxId.ButtonClick);
            }
            else if (_inventory.CountOf(id) <= 0)
            {
                _view.ShowMessage($"No {PowerUpNames.Display(id)} left. Win levels to earn more.");
            }
            else if (!_loadout.TryEquip(id))
            {
                _view.ShowMessage($"Only {_loadout.MaxSlots} power-ups per round. Tap one to swap it out.");
            }
            else
            {
                _audio.Play(SfxId.ButtonClick);
            }
            Refresh();
        }

        void OnStart()
        {
            _audio.Play(SfxId.ButtonClick);
            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.LoadoutConfirmed)
                .With("level", _levels?.CurrentIndex ?? -1)
                .With("equipped", string.Join(",", _loadout.Equipped)));
            _switcher.Change<PlayState>();
        }

        void OnBack()
        {
            _audio.Play(SfxId.ButtonClick);
            _switcher.Change<LevelSelectState>();
        }
    }
}
