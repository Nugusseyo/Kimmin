using System.Collections.Generic;
using JCJ;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>칸을 채우는 벌집 무늬. 가운데는 글자가 잘 읽히도록 옅고, 물결이 지나가는 자리의 칸이 밝아진다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class HexPattern : MaskableGraphic
    {
        [SerializeField, Min(4f), Tooltip("육각형의 반지름(px)")] private float radius = 22f;
        [SerializeField, Min(0f), Tooltip("육각형 사이의 틈(px)")] private float gap = 3f;
        [SerializeField, Tooltip("물결이 지나갈 때의 색")] private Color lit = new(1f, 0.2f, 0.18f, 0.7f);
        [SerializeField, Min(1f), Tooltip("물결의 폭(px)")] private float waveWidth = 230f;
        [SerializeField, Tooltip("가운데에서 이 거리(px)까지는 무늬가 옅고, 두 번째 거리부터 온전히 보인다")]
        private Vector2 quiet = new(190f, 520f);
        [SerializeField, Range(0f, 1f), Tooltip("가운데에 남기는 무늬의 진하기")] private float quietAlpha = 0.3f;

        private readonly List<Vector2> corners = new(6);
        private float wave = -10000f;
        private float flow;

        /// <summary>가운데에서 양옆으로 퍼지는 물결까지의 거리(px).</summary>
        public float Wave
        {
            get => wave;
            set
            {
                wave = value;
                SetVerticesDirty();
            }
        }

        /// <summary>무늬가 옆으로 흘러간 거리(px).</summary>
        public float Flow
        {
            get => flow;
            set
            {
                flow = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float stepX = radius * Mathf.Sqrt(3f), stepY = radius * 1.5f;
            int rows = Mathf.CeilToInt((rect.height * 0.5f + radius) / stepY);
            for (int row = -rows; row <= rows; row++)
            {
                float shift = flow + ((row & 1) == 0 ? 0f : stepX * 0.5f);
                int column = Mathf.FloorToInt((rect.xMin - shift) / stepX);
                for (float x = column * stepX + shift; x < rect.xMax + stepX; x += stepX, column++)
                    AddCell(vh, new Vector2(x, rect.center.y + row * stepY), rect.center.x, Noise(column, row));
            }
        }

        private void AddCell(VertexHelper vh, Vector2 position, float middle, float noise)
        {
            float distance = Mathf.Abs(position.x - middle);
            float near = Mathf.Clamp01(1f - Mathf.Abs(distance - wave) / waveWidth);
            // 칸마다 진하기를 달리해 찍어낸 무늬처럼 보이지 않게 한다.
            Color tint = color;
            tint.a *= 0.35f + 0.65f * noise;
            tint = Color.Lerp(tint, lit, near * near * (0.45f + 0.55f * noise));
            tint.a *= Mathf.Lerp(quietAlpha, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(quiet.x, quiet.y, distance)));

            corners.Clear();
            for (int i = 0; i < 6; i++) corners.Add(position + UiShape.Direction(30f + i * 60f) * (radius - gap * 0.5f));
            UiShape.AddConvex(vh, corners, tint);
        }

        private static float Noise(int column, int row) => Mathf.Repeat(Mathf.Sin(column * 12.9898f + row * 78.233f) * 43758.547f, 1f);
    }
}
