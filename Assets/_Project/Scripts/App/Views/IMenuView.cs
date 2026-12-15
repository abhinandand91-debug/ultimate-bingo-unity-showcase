using System;

namespace Bingo.App.Views
{
    /// <summary>The main menu screen.</summary>
    public interface IMenuView
    {
        event Action PlayClicked;
        event Action SoundToggled;
        /// <summary>The player wants to see the tutorial (again).</summary>
        event Action TutorialClicked;
        /// <summary>The player opened the shop.</summary>
        event Action ShopClicked;
        void SetHighScore(int highScore);
        void SetSoundOn(bool soundOn);
    }
}
