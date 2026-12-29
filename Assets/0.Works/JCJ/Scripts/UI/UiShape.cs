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

        /// <summary>가운데가 두껍고 양 끝으로 갈수록 뾰족해지는 호.</summary>
        public static void AddCrescent(VertexHelper vh, float distance, float half, float start, float sweep, Color tint)
        {
            var clear = tint;
            clear.a = 0f;
            var steps = Mathf.Max(2, Mathf.CeilToInt(sweep / DegreesPerStep));
            var first = vh.currentVertCount;
            for (var i = 0; i <= steps; i++)
            {
                var direction = Direction(start + sweep * i / steps);
                var thick = half * Mathf.Sin(Mathf.PI * i / steps);
                AddVertex(vh, direction * (distance - thick - Feather), clear);
                AddVertex(vh, direction * (distance - thick), tint);
                AddVertex(vh, direction * (distance + thick), tint);
                AddVertex(vh, direction * (distance + thick + Feather), clear);
            }
            for (var i = 0; i < steps; i++)
                for (var band = 0; band < 3; band++)
                {
                    var a = first + i * 4 + band;
                    vh.AddTriangle(a, a + 1, a + 5);
                    vh.AddTriangle(a, a + 5, a + 4);
                }
        }

        /// <summary>가운데를 가리키는 화살촉. 뒤쪽이 파여 있다.</summary>
        /// <param name="tip">중심에서 뾰족한 끝까지의 거리</param>
        /// <param name="expand">테두리를 그릴 때 사방으로 넓히는 양</param>
        public static void AddDart(VertexHelper vh, float degrees, float tip, float length, float half, float expand,
            Color tint)
        {
            var clear = tint;
            clear.a = 0f;
            var first = vh.currentVertCount;
            AddDartCorners(vh, degrees, tip, length, half, expand, tint);
            AddDartCorners(vh, degrees, tip, length, half, expand + Feather, clear);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
            for (var i = 0; i < 4; i++)
            {
                var next = (i + 1) % 4;
                vh.AddTriangle(first + i, first + 4 + i, first + 4 + next);
                vh.AddTriangle(first + i, first + 4 + next, first + next);
            }
        }

        private static void AddDartCorners(VertexHelper vh, float degrees, float tip, float length, float half,
            float expand, Color tint)
        {
            var forward = Direction(degrees);
            var side = Vector2.Perpendicular(forward) * (half + expand);
            // 뾰족한 끝은 옆보다 멀리 밀어야 테두리 굵기가 고르게 보인다.
            var back = forward * (tip + length + expand);
            AddVertex(vh, forward * (tip - expand * 2f), tint);
            AddVertex(vh, back - side, tint);
            AddVertex(vh, forward * (tip + length * 0.68f + expand), tint);
            AddVertex(vh, back + side, tint);
        }

        /// <summary>+ 모양으로 뻗는 빛. 축이 가장 밝고 옆과 끝으로 갈수록 사라져 테두리가 없다.</summary>
        /// <param name="waist">빛줄기 사이가 파인 곳까지의 거리. 작을수록 가늘다</param>
        public static void AddLightCross(VertexHelper vh, float length, float waist, Color tint)
        {
            var clear = tint;
            clear.a = 0f;
            var first = vh.currentVertCount;
            AddVertex(vh, Vector2.zero, tint);
            for (var i = 0; i < 8; i++) AddVertex(vh, Direction(i * 45f) * (i % 2 == 0 ? length : waist), clear);
            for (var i = 0; i < 8; i++) vh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % 8);
        }

        /// <summary>가운데 선이 가장 밝고 양옆으로 사라지는 호.</summary>
        public static void AddLightArc(VertexHelper vh, float distance, float half, float start, float sweep, Color tint)
        {
            var clear = tint;
            clear.a = 0f;
            var steps = Mathf.Max(1, Mathf.CeilToInt(sweep / DegreesPerStep));
            var first = vh.currentVertCount;
            for (var i = 0; i <= steps; i++)
            {
                var direction = Direction(start + sweep * i / steps);
                AddVertex(vh, direction * (distance - half), clear);
                AddVertex(vh, direction * distance, tint);
                AddVertex(vh, direction * (distance + half), clear);
            }
            for (var i = 0; i < steps; i++)
                for (var band = 0; band < 2; band++)
                {
                    var a = first + i * 3 + band;
                    vh.AddTriangle(a, a + 1, a + 4);
                    vh.AddTriangle(a, a + 4, a + 3);
                }
        }

        /// <summary>가운데가 밝고 바깥으로 사라지는 둥근 빛.</summary>
        public static void AddGlow(VertexHelper vh, float size, Color tint)
        {
            const int steps = 32;
            var middle = tint;
            var clear = tint;
            middle.a *= 0.4f;
            clear.a = 0f;
            var first = vh.currentVertCount;
            AddVertex(vh, Vector2.zero, tint);
            for (var i = 0; i < steps; i++)
            {
                var direction = Direction(360f * i / steps);
                AddVertex(vh, direction * (size * 0.45f), middle);
                AddVertex(vh, direction * size, clear);
            }
            for (var i = 0; i < steps; i++)
            {
                var a = first + 1 + i * 2;
                var b = first + 1 + (i + 1) % steps * 2;
                vh.AddTriangle(first, a, b);
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        private static void AddVertex(VertexHelper vh, Vector2 position, Color tint) =>
            vh.AddVert(position, tint, Vector4.zero);
    }
}
