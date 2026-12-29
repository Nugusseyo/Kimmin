using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>굵은 외곽선이 있고, 휘어진 꼬리가 말하는 입까지 이어지는 만화 말풍선 모양.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BubbleGraphic : MaskableGraphic
    {
        private const int CornerSteps = 5;
        private const int TailSteps = 8;

        [SerializeField] private Color outlineColor = new Color(0.08f, 0.05f, 0.07f);
        [SerializeField, Min(0)] private float outlineWidth = 3.5f;
        [SerializeField, Min(1)] private float corner = 16f;
        [SerializeField, Min(1)] private float tailWidth = 11f;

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

        /// <param name="target">꼬리 끝이 닿을 곳(말풍선 가운데 기준 픽셀)</param>
        /// <param name="length">몸통 밖으로 나오는 꼬리의 최대 길이</param>
        internal void PointTo(Vector2 target, float length)
        {
            var edge = ClosestInside(target);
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
            var half = size * 0.5f;
            if ((tail - ClosestInside(tail)).sqrMagnitude < 1f) return;
            var room = Vector2.Max(half - Vector2.one * (corner + tailWidth), Vector2.zero);
            // 위아래로 벗어나 있으면 위아래 변에서, 옆에 있으면 옆 변에서 곧게 나와 끝 쪽으로 휜다.
            var isVertical = Mathf.Abs(tail.y) > half.y;
            var root = isVertical
                ? new Vector2(Mathf.Clamp(tail.x, -room.x, room.x), Mathf.Sign(tail.y) * (half.y - outlineWidth))
                : new Vector2(Mathf.Sign(tail.x) * (half.x - outlineWidth), Mathf.Clamp(tail.y, -room.y, room.y));
            var bend = isVertical
                ? new Vector2(Mathf.Lerp(root.x, tail.x, 0.2f), Mathf.Lerp(root.y, tail.y, 0.65f))
                : new Vector2(Mathf.Lerp(root.x, tail.x, 0.65f), Mathf.Lerp(root.y, tail.y, 0.2f));

            var from = root;
            var side = Side(bend - root, tailWidth + expand);
            for (var i = 1; i <= TailSteps; i++)
            {
                var t = i / (float)TailSteps;
                var to = Vector2.Lerp(Vector2.Lerp(root, bend, t), Vector2.Lerp(bend, tail, t), t);
                var next = Side(to - from, tailWidth * (1f - t) + expand);
                AddStrip(vh, from, side, to, next, tint);
                from = to;
                side = next;
            }
            if (expand > 0f) AddStrip(vh, tail, side, tail + (tail - bend).normalized * (expand * 1.8f), Vector2.zero, tint);
        }

        private void AddStrip(VertexHelper vh, Vector2 from, Vector2 fromSide, Vector2 to, Vector2 toSide, Color tint)
        {
            points.Clear();
            points.Add(from - fromSide);
            points.Add(to - toSide);
            if (toSide.sqrMagnitude > 0.01f) points.Add(to + toSide);
            points.Add(from + fromSide);
            UiShape.AddConvex(vh, points, tint);
        }

        private static Vector2 Side(Vector2 forward, float width) => Vector2.Perpendicular(forward.normalized) * width;

        private Vector2 ClosestInside(Vector2 point)
        {
            var half = size * 0.5f;
            return new Vector2(Mathf.Clamp(point.x, -half.x, half.x), Mathf.Clamp(point.y, -half.y, half.y));
        }
    }
}
