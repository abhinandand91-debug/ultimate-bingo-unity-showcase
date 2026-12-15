using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>One power-up button: icon, charge badge, cooldown sweep and use/denied animations.</summary>
    public sealed class PowerUpButtonView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image face;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text label;
        [SerializeField] Image cooldownOverlay;
        [Tooltip("Dark overlay shown when the power-up can't be used for a reason other than its cooldown (no charges, nothing to affect).")]
        [SerializeField] Image disabledOverlay;
        [SerializeField] Image activeRing;
        [SerializeField] TMP_Text usesLabel;
        [SerializeField] GameObject usesBadge;

        Color _baseColor = Color.gray;
        float _restScale = 1f;
        Coroutine _anim;

        public event Action Clicked;

        void Awake() => button.onClick.AddListener(() => Clicked?.Invoke());

        public void Bind(PowerUpSkinSet.Entry skin)
        {
            _baseColor = skin.color;
            if (skin.face != null)
            {
                face.sprite = skin.face;
                face.type = Image.Type.Simple;
                face.preserveAspect = false;
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { pressedSprite = skin.facePressed != null ? skin.facePressed : skin.face };
            }
            icon.sprite = skin.icon;
            icon.gameObject.SetActive(skin.icon != null);
            label.text = skin.label;
            label.gameObject.SetActive(skin.icon == null && !string.IsNullOrEmpty(skin.label));
        }

        public void SetInteractable(bool value) => button.interactable = value;

        /// <summary>The scale the bar laid this button out at; animations pop around it.</summary>
        public void SetRestScale(float scale)
        {
            _restScale = scale;
            transform.localScale = Vector3.one * scale;
        }

        public void SetStatus(bool ready, float cooldown01, int usesLeft, float active01)
        {
            face.color = _baseColor;
            if (disabledOverlay != null) disabledOverlay.gameObject.SetActive(!ready && active01 <= 0f && cooldown01 <= 0f);
            cooldownOverlay.fillAmount = cooldown01;
            activeRing.gameObject.SetActive(active01 > 0f);
            activeRing.fillAmount = active01;
            usesBadge.SetActive(usesLeft >= 0);
            usesLabel.text = usesLeft.ToString();
        }

        public void PlayUsed() => Tween.Play(this, ref _anim, Pop());
        public void PlayDenied() => Tween.Play(this, ref _anim, Shake());

        IEnumerator Pop()
        {
            yield return Tween.Run(0.3f, k => transform.localScale = Vector3.one * Mathf.LerpUnclamped(_restScale * 1.25f, _restScale, k), Tween.OutBack);
        }

        IEnumerator Shake()
        {
            yield return Tween.Run(0.25f, k =>
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 4f) * 8f * (1f - k)));
            transform.localRotation = Quaternion.identity;
        }
    }
}
