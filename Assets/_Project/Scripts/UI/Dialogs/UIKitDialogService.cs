using System;
using AfterHours.UIKit;
using Bingo.App;
using Bingo.App.Flow;
using UnityEngine;

namespace Bingo.UI.Dialogs
{
    /// <summary>
    /// IDialogService backed by the AfterHours UIKit (DialogManager + AlertManager). If the UI is not wired
    /// (missing canvas or templates) it quietly behaves like <see cref="NullDialogService"/> instead of throwing.
    /// </summary>
    public sealed class UIKitDialogService : MonoBehaviour, IDialogService
    {
        [SerializeField] CanvasReferenceHolder canvases;
        [SerializeField] Canvas alertCanvas;
        [SerializeField] PauseDialog pauseTemplate;
        [SerializeField] ResultDialog resultTemplate;
        [SerializeField] ConfirmAlert confirmTemplate;

        readonly NullDialogService _fallback = new NullDialogService();
        BingoDialogManager _dialogs;
        BingoAlertManager _alerts;
        int _generation;

        bool Ready => _dialogs != null && _alerts != null;

        void Awake()
        {
            if (canvases == null || alertCanvas == null || pauseTemplate == null || resultTemplate == null || confirmTemplate == null)
            {
                Debug.LogWarning("UIKitDialogService: not fully wired, dialogs are disabled (headless fallback).", this);
                return;
            }

            _dialogs = gameObject.AddComponent<BingoDialogManager>();
            _dialogs.Setup(canvases);
            _dialogs.RegisterDialog(() => Instantiate(pauseTemplate), 0, true, UIAnimationType.Pop, UIAnimationType.Pop);
            _dialogs.RegisterDialog(() => Instantiate(resultTemplate), 0, true, UIAnimationType.Pop, UIAnimationType.Fade);

            _alerts = gameObject.AddComponent<BingoAlertManager>();
            _alerts.Setup(alertCanvas);
            _alerts.RegisterAlert(() => Instantiate(confirmTemplate));
        }

        public void ShowPause(Action onResume, Action onQuit)
        {
            if (!Ready) { _fallback.ShowPause(onResume, onQuit); return; }
            int token = _generation;
            _dialogs.ShowDialog<PauseDialog>(new PauseDialogData
            {
                OnResume = onResume, OnQuit = onQuit, IsStillWanted = () => token == _generation
            });
        }

        public void ShowResult(GameResult result, Action onPlayAgain, Action onMenu, Action onNext = null)
        {
            if (!Ready) { _fallback.ShowResult(result, onPlayAgain, onMenu, onNext); return; }
            int token = _generation;
            _dialogs.ShowDialog<ResultDialog>(new ResultDialogData
            {
                Result = result, OnPlayAgain = onPlayAgain, OnMenu = onMenu, OnNext = onNext, IsStillWanted = () => token == _generation
            });
        }

        public void Confirm(string title, string message, Action<bool> onAnswered)
        {
            if (!Ready) { _fallback.Confirm(title, message, onAnswered); return; }
            int token = _generation;
            _alerts.ShowAlert<ConfirmAlert>(
                status => { if (token == _generation) onAnswered?.Invoke(status == AlertCloseStatus.eAccepted); },
                AlertPreDisplayAction.eNone,
                new ConfirmAlertData { Title = title, Message = message });
        }

        public void CloseAll()
        {
            _generation++;                       // pending callbacks and queued shows become stale
            if (!Ready) return;
            _dialogs.CloseAllImmediately();
            var alert = _alerts.CurrentAlert;
            if (alert != null) alert.CloseAlert(AlertCloseStatus.eNotSpecified);
        }
    }
}
