using System;
using AfterHours.UIKit;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI.Dialogs
{
    /// <summary>What the pause dialog needs: what to do on resume and on quit.</summary>
    public sealed class PauseDialogData
    {
        public Action OnResume;
        public Action OnQuit;
        public Func<bool> IsStillWanted;
    }

    /// <summary>The pause popup: Resume and Quit.</summary>
    public sealed class PauseDialog : Dialog
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button quitButton;

        PauseDialogData _data;

        void Awake()
        {
            resumeButton.onClick.AddListener(Resume);
            quitButton.onClick.AddListener(Quit);
        }

        public override void UpdateDetails(object data)
        {
            _data = data as PauseDialogData;
            if (_data?.IsStillWanted != null && !_data.IsStillWanted()) OnCloseDialog();
        }

        public override void OnBackButtonClicked() => Resume();

        void Resume() => _data?.OnResume?.Invoke();
        void Quit() => _data?.OnQuit?.Invoke();
    }
}
