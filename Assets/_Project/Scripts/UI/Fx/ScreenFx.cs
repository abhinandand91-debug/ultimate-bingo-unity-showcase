using System.Collections.Generic;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>
    /// Ambient particles that belong to one screen (menu or gameplay). Screens fade rather than deactivate, so it
    /// watches the screen's alpha and starts or stops its effects as the screen appears and disappears.
    /// </summary>
    public sealed class ScreenFx : MonoBehaviour
    {
        [SerializeField] PrefabFxPlayer fx;
        [SerializeField] CanvasGroup screen;
        [Tooltip("Each bottom effect is started at every one of these points.")]
        [SerializeField] RectTransform[] bottomPoints = new RectTransform[0];
        [SerializeField] RectTransform centre;
        [SerializeField] FxId[] bottomEffects = new FxId[0];
        [SerializeField] FxId[] centreEffects = new FxId[0];

        readonly List<GameObject> _running = new List<GameObject>();

        void Update()
        {
            if (fx == null || screen == null) return;

            bool visible = screen.alpha > 0.5f;
            if (visible && _running.Count == 0)
            {
                foreach (var point in bottomPoints)
                    if (point != null) foreach (var id in bottomEffects) _running.AddRange(fx.Loop(id, point.position));
                if (centre != null) foreach (var id in centreEffects) _running.AddRange(fx.Loop(id, centre.position));
            }
            else if (!visible && _running.Count > 0)
            {
                fx.Stop(_running);
            }
        }

        void OnDisable()
        {
            if (fx != null) fx.Stop(_running);
        }
    }
}
