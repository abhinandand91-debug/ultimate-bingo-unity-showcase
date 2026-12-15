using System;
using System.Collections.Generic;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;

namespace Bingo.App
{
    // Null objects: the game flow talks to these when a real view/service is missing, inactive or not wanted
    // (headless runs, tests, a scene without a given screen). They accept every call and do nothing, so the
    // game never depends on a UI being present and never throws because one is not.

    /// <summary>Does-nothing card, used when the scene has no board.</summary>
    public sealed class NullBoardView : IBoardView
    {
        public event Action<int> CellClicked { add { } remove { } }
        public void Build(int rows, int columns, string columnLetters) { }
        public void SetNumber(int index, string text) { }
        public void SetState(int index, CellVisualState state) { }
        public void PlayWrongFeedback(int index) { }
        public void HighlightCells(IReadOnlyList<int> indices) { }
        public void SetInteractable(bool interactable) { }
        public void ShowHint(IReadOnlyList<int> indices, float seconds) { }
        public void PlayShieldFeedback(int index) { }
        public void SetNearWinCells(IReadOnlyList<int> indices) { }
    }

    /// <summary>Does-nothing ball strip.</summary>
    public sealed class NullCallerView : ICallerView
    {
        public void PushBall(BingoBall ball, bool golden) { }
        public void ShowNextPreview(BingoBall ball, bool golden) { }
        public void SetFrozen(bool frozen) { }
        public void SetLiveBallHot(bool hot) { }
        public void SetTimer(float normalized) { }
        public void Clear() { }
    }

    /// <summary>Does-nothing HUD.</summary>
    public sealed class NullHudView : IHudView
    {
        public event Action PauseClicked { add { } remove { } }
        public void SetScore(int score) { }
        public void SetStreak(int streak) { }
        public void SetClock(int seconds, bool urgent) { }
        public void SetProgress(int called, int total) { }
        public void SetObjective(string text) { }
        public void ShowToast(string message, ToastKind kind) { }
        public void Clear() { }
    }

    /// <summary>Does-nothing power-up bar.</summary>
    public sealed class NullPowerUpBarView : IPowerUpBarView
    {
        public event Action<PowerUpId> Clicked { add { } remove { } }
        public void Build(IReadOnlyList<PowerUpId> ids) { }
        public void SetStatus(PowerUpId id, bool ready, float cooldown01, int usesLeft, float active01) { }
        public void PlayUsed(PowerUpId id) { }
        public void PlayDenied(PowerUpId id) { }
        public void SetInteractable(bool interactable) { }
    }

    /// <summary>Does-nothing celebration.</summary>
    public sealed class NullCelebrationView : ICelebrationView
    {
        public void Celebrate(CelebrationKind kind) { }
    }

    /// <summary>Does-nothing effects layer.</summary>
    public sealed class NullEffectsView : IEffectsView
    {
        public void CellMarked(int index, int points, bool liveBall, bool freeDaub) { }
        public void CellRejected(int index) { }
        public void ShieldBlocked(int index) { }
        public void LineCompleted(IReadOnlyList<int> cells, bool blackout) { }
        public void GoldenBallCalled() { }
        public void PowerUpUsed(PowerUpId id) { }
        public void FreezeChanged(bool frozen) { }
        public void ShieldChanged(bool active) { }
        public void MultiplierChanged(int factor) { }
        public void CompassHint(IReadOnlyList<int> cells) { }
        public void NextBallRevealed() { }
        public void TimeAdded(int seconds) { }
        public void StreakMilestone(int streak) { }
        public void SetTimePressure(bool on) { }
        public void Clear() { }
    }

    /// <summary>Does-nothing level grid.</summary>
    public sealed class NullLevelSelectView : ILevelSelectView
    {
        public event Action<int> LevelChosen { add { } remove { } }
        public event Action BackClicked { add { } remove { } }
        public void Show(IReadOnlyList<LevelCardInfo> levels) { }
    }

    /// <summary>Does-nothing loadout screen.</summary>
    public sealed class NullLoadoutView : ILoadoutView
    {
        public event Action<PowerUpId> ToggleClicked { add { } remove { } }
        public event Action StartClicked { add { } remove { } }
        public event Action BackClicked { add { } remove { } }
        public void Show(LoadoutScreenInfo info) { }
        public void ShowMessage(string message) { }
    }

    /// <summary>Does-nothing tutorial overlay.</summary>
    public sealed class NullFtueView : IFtueView
    {
        public event Action ContinueClicked { add { } remove { } }
        public event Action SkipClicked { add { } remove { } }
        public void Show(FtueStepInfo step) { }
        public void Hide() { }
    }

    /// <summary>Does-nothing shop screen.</summary>
    public sealed class NullShopView : IShopView
    {
        public event Action<string> BuyClicked { add { } remove { } }
        public event Action RestoreClicked { add { } remove { } }
        public event Action BackClicked { add { } remove { } }
        public void Show(IReadOnlyList<ShopTileInfo> tiles, bool storeAvailable) { }
        public void ShowMessage(string message) { }
        public void SetBusy(bool busy) { }
    }

    /// <summary>Does-nothing menu.</summary>
    public sealed class NullMenuView : IMenuView
    {
        public event Action PlayClicked { add { } remove { } }
        public event Action SoundToggled { add { } remove { } }
        public event Action TutorialClicked { add { } remove { } }
        public event Action ShopClicked { add { } remove { } }
        public void SetHighScore(int highScore) { }
        public void SetSoundOn(bool soundOn) { }
    }

    /// <summary>Does-nothing loading screen.</summary>
    public sealed class NullBootView : IBootView
    {
        public event Action PlayClicked { add { } remove { } }
        public event Action RetryClicked { add { } remove { } }
        public void SetProgress(float normalized, string label) { }
        public void ShowReady() { }
        public void ShowError(string message) { }
        public void HideError() { }
    }

    /// <summary>Does-nothing screen switcher.</summary>
    public sealed class NullScreenService : IScreenService
    {
        public void ShowOnly(params ScreenId[] screens) { }
    }

    /// <summary>Does-nothing audio, used when there is no audio service.</summary>
    public sealed class NullAudioService : IAudioService
    {
        public bool Muted { get; set; }
        public void Play(SfxId sfx) { }
        public void PlayDelayed(SfxId sfx, float seconds) { }
        public void PlayMusic(MusicId music) { }
        public void StopMusic() { }
    }

    /// <summary>
    /// Headless dialogs. Nothing is shown: pause resumes at once, confirmations are accepted and the result
    /// is simply left to the caller to observe (so a headless run never loops by itself).
    /// </summary>
    public sealed class NullDialogService : IDialogService
    {
        public void ShowPause(Action onResume, Action onQuit) => onResume?.Invoke();
        public void ShowResult(GameResult result, Action onPlayAgain, Action onMenu, Action onNext = null) { }
        public void Confirm(string title, string message, Action<bool> onAnswered) => onAnswered?.Invoke(true);
        public void CloseAll() { }
    }
}
