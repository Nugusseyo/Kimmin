using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>굵은 외곽선과 꼬리가 있는 만화 말풍선 모양.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BubbleGraphic : MaskableGraphic
    {
        private const int CornerSteps = 5;

        [SerializeField] private Color outlineColor = new Color(0.08f, 0.05f, 0.07f);
        [SerializeField, Min(0)] private float outlineWidth = 3.5f;
        [SerializeField, Min(1)] private float corner = 16f;
        [SerializeField, Min(1)] private float tailWidth = 9f;

        private readonly List<Vector2> points = new List<Vector2>();
        private Vector2 size = new Vector2(160f, 50f);
        private Vector2 tail = new Vector2(0f, -45f);

        /// <summary>외곽선을 뺀 몸통의 크기(픽셀).</summary>
        internal Vector2 Size
        {
            get => size;
            set
            {
                size = value;
                SetVerticesDirty();
            }
        }

        /// <param name="target">꼬리가 가리키는 곳(말풍선 가운데 기준 픽셀)</param>
        /// <param name="length">몸통 밖으로 나오는 꼬리의 최대 길이</param>
        internal void PointTo(Vector2 target, float length)
        {
            var edge = ClosestInside(target, 0f);
            var tip = edge + Vector2.ClampMagnitude(target - edge, length);
            if ((tip - tail).sqrMagnitude < 0.01f) return;
            tail = tip;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            AddTail(vh, outlineWidth, outlineColor);
            AddBody(vh, outlineWidth, outlineColor);
            AddBody(vh, 0f, color);
            AddTail(vh, 0f, color);
        }

        private void AddBody(VertexHelper vh, float expand, Color tint)
        {
            points.Clear();
            var center = size * 0.5f - Vector2.one * corner;
            for (var i = 0; i < 4; i++)
            {
                var side = new Vector2(i is 0 or 3 ? center.x : -center.x, i < 2 ? center.y : -center.y);
                for (var step = 0; step <= CornerSteps; step++)
                    points.Add(side + UiShape.Direction(90f * (i + step / (float)CornerSteps)) * (corner + expand));
            }
            UiShape.AddConvex(vh, points, tint);
        }

        private void AddTail(VertexHelper vh, float expand, Color tint)
        {
            var root = ClosestInside(tail, corner);
            var forward = (tail - root).normalized;
            var side = Vector2.Perpendicular(forward) * (tailWidth + expand);
            points.Clear();
            points.Add(root - side);
            points.Add(tail + forward * (expand * 1.8f));
            points.Add(root + side);
            UiShape.AddConvex(vh, points, tint);
        }

        private Vector2 ClosestInside(Vector2 point, float inset)
        {
            var half = size * 0.5f - Vector2.one * inset;
            return new Vector2(Mathf.Clamp(point.x, -half.x, half.x), Mathf.Clamp(point.y, -half.y, half.y));
        }
    }
}
