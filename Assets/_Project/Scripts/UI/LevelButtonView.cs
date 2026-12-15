using System;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>One tile on the level-select screen: number, goal, earned stars, and a lock when it isn't available yet.</summary>
    public sealed class LevelButtonView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image face;
        [SerializeField] TMP_Text numberLabel;
        [SerializeField] TMP_Text goalLabel;
        [SerializeField] Image[] stars;
        [SerializeField] Sprite starFilled;
        [SerializeField] Sprite starEmpty;
        [SerializeField] GameObject lockOverlay;
        [SerializeField] Sprite unlockedFace;
        [SerializeField] Sprite lockedFace;

        public event Action<int> Clicked;

        int _index;

        void Awake() => button.onClick.AddListener(() => Clicked?.Invoke(_index));

        public void Bind(LevelCardInfo info)
        {
            _index = info.Index;
            numberLabel.text = (info.Index + 1).ToString();
            goalLabel.text = info.ObjectiveText;
            button.interactable = info.Unlocked;
            if (lockOverlay != null) lockOverlay.SetActive(!info.Unlocked);
            if (face != null && unlockedFace != null && lockedFace != null) face.sprite = info.Unlocked ? unlockedFace : lockedFace;

            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].gameObject.SetActive(info.Unlocked);
                stars[i].sprite = i < info.Stars ? starFilled : starEmpty;
            }
        }
    }
}
