using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>조준 UI가 함께 쓰는 선, 호, 마름모, 볼록 다각형 메시 생성 함수.</summary>
    internal static class UiShape
    {
        private const float Feather = 1.2f;
        private const float DegreesPerStep = 6f;

        public static Vector2 Direction(float degrees)
        {
            var radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        // Overlay 캔버스에는 MSAA가 적용되지 않아 가장자리를 투명하게 풀어 계단 현상을 막는다.
        public static void AddArc(VertexHelper vh, float distance, float half, float start, float sweep, Color tint)
        {
            var clear = tint;
            clear.a = 0f;
            var steps = Mathf.Max(1, Mathf.CeilToInt(sweep / DegreesPerStep));
            var first = vh.currentVertCount;
            for (var i = 0; i <= steps; i++)
            {
                var direction = Direction(start + sweep * i / steps);
                AddVertex(vh, direction * (distance - half - Feather), clear);
                AddVertex(vh, direction * (distance - half), tint);
                AddVertex(vh, direction * (distance + half), tint);
                AddVertex(vh, direction * (distance + half + Feather), clear);
            }
            for (var i = 0; i < steps; i++)
                for (var band = 0; band < 3; band++)
                {
                    var a = first + i * 4 + band;
                    vh.AddTriangle(a, a + 1, a + 5);
                    vh.AddTriangle(a, a + 5, a + 4);
                }
        }

        public static void AddLine(VertexHelper vh, Vector2 from, Vector2 to, float half, Color tint)
        {
            var clear = tint;
            clear.a = 0f;
            var normal = Vector2.Perpendicular((to - from).normalized);
            var first = vh.currentVertCount;
            for (var i = 0; i < 2; i++)
            {
                var point = i == 0 ? from : to;
                AddVertex(vh, point - normal * (half + Feather), clear);
                AddVertex(vh, point - normal * half, tint);
                AddVertex(vh, point + normal * half, tint);
                AddVertex(vh, point + normal * (half + Feather), clear);
            }
            for (var band = 0; band < 3; band++)
            {
                var a = first + band;
                vh.AddTriangle(a, a + 1, a + 5);
                vh.AddTriangle(a, a + 5, a + 4);
            }
        }

        public static void AddDiamond(VertexHelper vh, float size, Color tint)
        {
            var clear = tint;
            clear.a = 0f;
            var center = vh.currentVertCount;
            AddVertex(vh, Vector2.zero, tint);
            for (var i = 0; i < 4; i++)
            {
                AddVertex(vh, Direction(i * 90f) * size, tint);
                AddVertex(vh, Direction(i * 90f) * (size + Feather * 1.5f), clear);
            }
            for (var i = 0; i < 4; i++)
            {
                var a = center + 1 + i * 2;
                var b = center + 1 + (i + 1) % 4 * 2;
                vh.AddTriangle(center, a, b);
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        /// <param name="points">시계 반대 방향으로 이은 꼭짓점</param>
        public static void AddConvex(VertexHelper vh, List<Vector2> points, Color tint)
        {
            var clear = tint;
            clear.a = 0f;
            var count = points.Count;
            var first = vh.currentVertCount;
            for (var i = 0; i < count; i++)
            {
                var before = (points[i] - points[(i + count - 1) % count]).normalized;
                var after = (points[(i + 1) % count] - points[i]).normalized;
                var outward = -Vector2.Perpendicular(before + after).normalized;
                AddVertex(vh, points[i], tint);
                AddVertex(vh, points[i] + outward * Feather, clear);
            }
            for (var i = 0; i < count; i++)
            {
                var a = first + i * 2;
                var b = first + (i + 1) % count * 2;
                if (i > 0 && i < count - 1) vh.AddTriangle(first, a, b);
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        private static void AddVertex(VertexHelper vh, Vector2 position, Color tint) =>
            vh.AddVert(position, tint, Vector4.zero);
    }
}
