using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>느낌표가 든 작은 세모 표지판을 한 줄로 되풀이한다. 띠의 글자 사이마다 하나씩 끼운다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class WarningMarks : MaskableGraphic
    {
        [SerializeField, Tooltip("느낌표의 색")] private Color ink = new(0.55f, 0.02f, 0.05f);

        private float step;
        private float offset;

        /// <param name="spacing">표지판 사이의 거리(px)</param>
        /// <param name="start">칸의 왼쪽 끝에서 첫 표지판까지의 거리(px)</param>
        public void Place(float spacing, float start)
        {
            step = spacing;
            offset = Mathf.Repeat(start, spacing);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (step <= 0f) return;
            Rect rect = rectTransform.rect;
            for (float x = rect.xMin + offset; x < rect.xMax + step; x += step) AddMark(vh, x, rect);
        }

        private void AddMark(VertexHelper vh, float x, Rect rect)
        {
            float height = rect.height;
            // 정삼각형의 무게중심은 밑변에서 높이의 1/3에 있다.
            Vector2 center = new(x, rect.yMin + height / 3f);
            AddTriangle(vh, center, height * 2f / 3f);
            float bar = height * 0.07f;
            float bottom = center.y - height * 0.02f, top = center.y + height * 0.32f;
            AddQuad(vh, x, bottom, bar * 0.8f, top, bar * 1.3f);
            AddQuad(vh, x, bottom - height * 0.2f, bar, bottom - height * 0.07f, bar);
        }

        private void AddTriangle(VertexHelper vh, Vector2 center, float radius)
        {
            const float feather = 2f;
            Color clear = color;
            clear.a = 0f;
            int first = vh.currentVertCount;
            for (int i = 0; i < 3; i++)
            {
                float angle = (90f - i * 120f) * Mathf.Deg2Rad;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(center + direction * radius, color, Vector2.zero);
                vh.AddVert(center + direction * (radius + feather), clear, Vector2.zero);
            }
            vh.AddTriangle(first, first + 2, first + 4);
            for (int i = 0; i < 3; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % 3 * 2;
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        private void AddQuad(VertexHelper vh, float x, float bottom, float bottomHalf, float top, float topHalf)
        {
            int first = vh.currentVertCount;
            vh.AddVert(new Vector3(x - bottomHalf, bottom), ink, Vector2.zero);
            vh.AddVert(new Vector3(x - topHalf, top), ink, Vector2.zero);
            vh.AddVert(new Vector3(x + topHalf, top), ink, Vector2.zero);
            vh.AddVert(new Vector3(x + bottomHalf, bottom), ink, Vector2.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
