using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>
    /// A few soft bubbles drifting up behind the board. Pure decoration, so it lives on its own nested canvas:
    /// moving it never forces the rest of the UI to rebuild.
    /// </summary>
    public sealed class AmbientBubblesView : MonoBehaviour
    {
        [SerializeField] RectTransform area;
        [SerializeField] Sprite bubbleSprite;
        [SerializeField, Min(0)] int count = 12;
        [SerializeField] Color tint = new Color(1f, 1f, 1f, 0.10f);
        [SerializeField] Vector2 sizeRange = new Vector2(40f, 150f);
        [SerializeField] Vector2 speedRange = new Vector2(25f, 70f);

        RectTransform[] _bubbles;
        float[] _speed, _phase;

        void Awake()
        {
            if (area == null || bubbleSprite == null || count == 0) { enabled = false; return; }

            _bubbles = new RectTransform[count];
            _speed = new float[count];
            _phase = new float[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Bubble", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(area, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                float size = Random.Range(sizeRange.x, sizeRange.y);
                rt.sizeDelta = new Vector2(size, size);
                var image = go.GetComponent<Image>();
                image.sprite = bubbleSprite;
                image.color = new Color(tint.r, tint.g, tint.b, tint.a * Random.Range(0.5f, 1f));
                image.raycastTarget = false;

                _bubbles[i] = rt;
                _speed[i] = Random.Range(speedRange.x, speedRange.y);
                _phase[i] = Random.value * 6.28f;
                rt.anchoredPosition = new Vector2(Random.Range(-0.5f, 0.5f) * area.rect.width, Random.value * area.rect.height);
            }
        }

        void Update()
        {
            float height = area.rect.height, width = area.rect.width;
            for (int i = 0; i < _bubbles.Length; i++)
            {
                var p = _bubbles[i].anchoredPosition;
                p.y += _speed[i] * Time.unscaledDeltaTime;
                p.x += Mathf.Sin(Time.unscaledTime * 0.6f + _phase[i]) * 12f * Time.unscaledDeltaTime;
                if (p.y > height + 200f)
                {
                    p.y = -200f;
                    p.x = Random.Range(-0.5f, 0.5f) * width;
                }
                _bubbles[i].anchoredPosition = p;
            }
        }
    }
}
