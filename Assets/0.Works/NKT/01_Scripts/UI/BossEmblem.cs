using System.Collections.Generic;
using JCJ;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>발바닥에 금지선을 그은 마름모 표식. 보스들이 모두 퍼리를 반대하는 쪽이라 이 표식을 쓴다. 칸의 높이에 맞춰 그린다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class BossEmblem : MaskableGraphic
    {
        [SerializeField, Tooltip("바탕의 색")] private Color plate = new(0.13f, 0.02f, 0.04f, 0.97f);
        [SerializeField, Tooltip("테두리와 금지선의 색")] private Color accent = new(1f, 0.16f, 0.16f);
        [SerializeField, Min(0f), Tooltip("퍼지는 테두리가 나아가는 거리(px)")] private float pulseReach = 46f;

        private readonly List<Vector2> points = new(24);
        private float pulse = 1f;

        /// <summary>테두리가 바깥으로 퍼진 정도. 0에서 시작해 1이면 사라진다.</summary>
        public float Pulse
        {
            get => pulse;
            set
            {
                pulse = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float size = rectTransform.rect.height * 0.5f;
            if (pulse < 1f)
            {
                Color ring = accent;
                ring.a *= (1f - pulse) * (1f - pulse);
                AddFrame(vh, size + pulseReach * pulse, 2.5f, ring);
            }
            UiShape.AddDiamond(vh, size, plate);
            AddFrame(vh, size - 5f, 2.2f, accent);
            AddFrame(vh, size - 13f, 0.8f, accent);
            // 네 모서리의 작은 못
            for (int i = 0; i < 4; i++) AddEllipse(vh, UiShape.Direction(i * 90f) * (size - 21f), 1.8f, 1.8f, 0f, accent);

            AddPaw(vh, size * 0.0165f);
            Vector2 end = UiShape.Direction(45f) * (size * 0.55f);
            UiShape.AddLine(vh, -end, end, size * 0.1f, plate);
            UiShape.AddLine(vh, -end, end, size * 0.052f, accent);
        }

        // 웨이브 진행도와 같은 모양의 발바닥. 수치는 배율 1일 때의 px이다.
        private void AddPaw(VertexHelper vh, float scale)
        {
            AddEllipse(vh, new Vector2(0f, -9.5f) * scale, 14.5f * scale, 10.5f * scale, 0f, color);
            AddEllipse(vh, new Vector2(-6.5f, -13f) * scale, 8f * scale, 7f * scale, 0f, color);
            AddEllipse(vh, new Vector2(6.5f, -13f) * scale, 8f * scale, 7f * scale, 0f, color);
            for (int side = -1; side <= 1; side += 2)
            {
                AddEllipse(vh, new Vector2(side * 7.2f, 14f) * scale, 5.2f * scale, 7.6f * scale, 0f, color);
                AddEllipse(vh, new Vector2(side * 18f, 4f) * scale, 4.9f * scale, 7f * scale, side * -14f, color);
            }
        }

        private void AddEllipse(VertexHelper vh, Vector2 center, float halfWidth, float halfHeight, float degrees, Color tint)
        {
            Vector2 right = UiShape.Direction(degrees), up = Vector2.Perpendicular(right);
            points.Clear();
            for (int i = 0; i < 24; i++)
            {
                Vector2 direction = UiShape.Direction(i * 15f);
                points.Add(center + right * (direction.x * halfWidth) + up * (direction.y * halfHeight));
            }
            UiShape.AddConvex(vh, points, tint);
        }

        private static void AddFrame(VertexHelper vh, float size, float half, Color tint)
        {
            const float feather = 1.6f;
            Color clear = tint;
            clear.a = 0f;
            // 꼭짓점은 변보다 √2배 멀리 밀어야 변의 굵기가 half의 두 배가 된다.
            half *= Mathf.Sqrt(2f);
            int first = vh.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                Vector2 direction = UiShape.Direction(i * 90f);
                vh.AddVert(direction * (size - half - feather), clear, Vector2.zero);
                vh.AddVert(direction * (size - half), tint, Vector2.zero);
                vh.AddVert(direction * (size + half), tint, Vector2.zero);
                vh.AddVert(direction * (size + half + feather), clear, Vector2.zero);
            }
            for (int i = 0; i < 4; i++)
                for (int band = 0; band < 3; band++)
                {
                    int a = first + i * 4 + band, b = first + (i + 1) % 4 * 4 + band;
                    vh.AddTriangle(a, a + 1, b + 1);
                    vh.AddTriangle(a, b + 1, b);
                }
        }
    }
}
