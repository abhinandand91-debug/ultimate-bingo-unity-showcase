using AfterHours.UIKit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI.Dialogs
{
    /// <summary>The text a confirm alert shows.</summary>
    public sealed class ConfirmAlertData
    {
        public string Title;
        public string Message;
    }

    /// <summary>Small yes/no alert. Accepted = yes; anything else (no, back button) = no.</summary>
    public sealed class ConfirmAlert : Alert
    {
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text messageLabel;
        [SerializeField] Button yesButton;
        [SerializeField] Button noButton;

        void Awake()
        {
            yesButton.onClick.AddListener(() => CloseAlert(AlertCloseStatus.eAccepted));
            noButton.onClick.AddListener(() => CloseAlert(AlertCloseStatus.eDeclined));
        }

        public override void SetDetails(object data)
        {
            if (data is ConfirmAlertData d)
            {
                titleLabel.text = d.Title;
                messageLabel.text = d.Message;
            }
        }

        public override void OnClickBackButton() => CloseAlert(AlertCloseStatus.eDeclined);
    }
}
