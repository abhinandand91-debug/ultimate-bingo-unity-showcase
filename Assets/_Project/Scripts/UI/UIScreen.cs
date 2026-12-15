using System.Collections;
using Bingo.App;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>A fullscreen UI root that fades in/out. Stays active so it can animate; visibility is alpha + raycast.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIScreen : MonoBehaviour
    {
        [SerializeField] ScreenId id;
        [SerializeField] float fadeSeconds = 0.2f;

        CanvasGroup _group;
        Coroutine _fade;

        public ScreenId Id => id;

        void Awake() => _group = GetComponent<CanvasGroup>();

        public void SetVisible(bool visible, bool instant = false)
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();

            _group.interactable = visible;
            _group.blocksRaycasts = visible;

            if (instant || !isActiveAndEnabled)
            {
                _group.alpha = visible ? 1f : 0f;
                return;
            }
            Tween.Play(this, ref _fade, Fade(visible ? 1f : 0f));
        }

        IEnumerator Fade(float target)
        {
            float from = _group.alpha;
            yield return Tween.Run(fadeSeconds, k => _group.alpha = Mathf.Lerp(from, target, k));
        }
    }
}
