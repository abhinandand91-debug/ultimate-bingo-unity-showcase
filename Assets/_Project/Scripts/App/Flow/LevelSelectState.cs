using System.Collections.Generic;
using Bingo.App.Views;
using Bingo.Core;

namespace Bingo.App.Flow
{
    /// <summary>Shows the level grid. Choosing an unlocked level opens the loadout screen (or starts the round if there is none).</summary>
    public sealed class LevelSelectState : IGameState
    {
        readonly ILevelSelectView _view;
        readonly ILevelContext _levels;
        readonly IProgressService _progress;
        readonly IScreenService _screens;
        readonly IAudioService _audio;
        readonly IStateSwitcher _switcher;
        readonly ILoadout _loadout;
        readonly IAnalyticsService _analytics;

        /// <param name="loadout">When given, choosing a level opens the loadout screen first; otherwise the round starts at once.</param>
        public LevelSelectState(ILevelSelectView view, ILevelContext levels, IProgressService progress, IScreenService screens,
            IAudioService audio, IStateSwitcher switcher, ILoadout loadout = null, IAnalyticsService analytics = null)
        {
            _loadout = loadout;
            _analytics = analytics ?? new NullAnalyticsService();
            _view = view ?? new NullLevelSelectView();
            _levels = levels;
            _progress = progress;
            _screens = screens ?? new NullScreenService();
            _audio = audio ?? new NullAudioService();
            _switcher = switcher;
        }

        public void Enter()
        {
            int unlocked = _progress.UnlockedLevelCount;
            var cards = new List<LevelCardInfo>(_levels.Count);
            for (int i = 0; i < _levels.Count; i++)
            {
                var level = _levels.Get(i);
                cards.Add(new LevelCardInfo(i, level.title, ObjectiveText.Full(level.Objective), _progress.StarsFor(i), i < unlocked));
            }

            _view.Show(cards);
            _screens.ShowOnly(ScreenId.LevelSelect);
            _view.LevelChosen += OnChosen;
            _view.BackClicked += OnBack;
        }

        public void Exit()
        {
            _view.LevelChosen -= OnChosen;
            _view.BackClicked -= OnBack;
        }

        void OnChosen(int index)
        {
            if (index < 0 || index >= _levels.Count || index >= _progress.UnlockedLevelCount) return;   // locked
            _audio.Play(SfxId.ButtonClick);
            _levels.Select(index);
            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.LevelSelected).With("level", index).With("stars_before", _progress.StarsFor(index)));
            if (_loadout != null) _switcher.Change<LoadoutState>();
            else _switcher.Change<PlayState>();
        }

        void OnBack()
        {
            _audio.Play(SfxId.ButtonClick);
            _switcher.Change<MenuState>();
        }
    }
}
