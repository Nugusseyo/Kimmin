using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>골드 숫자 옆의 동전. 이미지 없이 메시로 그린다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CoinGraphic : MaskableGraphic
    {
        [SerializeField] private Color outlineColor = new Color(0.08f, 0.05f, 0.07f);
        [SerializeField] private Color shineColor = new Color(1f, 0.95f, 0.6f);
        [SerializeField, Min(0)] private float outlineWidth = 3f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var radius = rectTransform.rect.width * 0.5f;
            AddDisc(vh, radius, outlineColor);
            AddDisc(vh, radius - outlineWidth, color);
            UiShape.AddArc(vh, radius * 0.5f, radius * 0.1f, 100f, 100f, shineColor);
        }

        private static void AddDisc(VertexHelper vh, float radius, Color tint) =>
            UiShape.AddArc(vh, radius * 0.5f, radius * 0.5f, 0f, 360f, tint);
    }
}
