using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>Blends an Image from one colour at its top to another at its bottom (works with sliced sprites too).</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class UiGradient : BaseMeshEffect
    {
        [SerializeField] Color top = Color.white;
        [SerializeField] Color bottom = Color.white;

        public void SetColors(Color topColor, Color bottomColor)
        {
            top = topColor;
            bottom = bottomColor;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            var rect = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                float t = Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y);   // 0 at the bottom, 1 at the top
                vertex.color = (Color32)((Color)vertex.color * Color.Lerp(bottom, top, t));
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
