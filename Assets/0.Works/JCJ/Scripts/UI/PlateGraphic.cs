using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>안내 카드와 띠의 바탕이 되는 기울어진 판.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlateGraphic : MaskableGraphic
    {
        [Tooltip("위쪽을 오른쪽으로 기울이는 정도(픽셀)")]
        [SerializeField] private float skew = 14f;

        private readonly List<Vector2> points = new List<Vector2>();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var area = rectTransform.rect;
            points.Clear();
            points.Add(new Vector2(area.xMin, area.yMin));
            points.Add(new Vector2(area.xMax, area.yMin));
            points.Add(new Vector2(area.xMax + skew, area.yMax));
            points.Add(new Vector2(area.xMin + skew, area.yMax));
            UiShape.AddConvex(vh, points, color);
        }
    }
}
