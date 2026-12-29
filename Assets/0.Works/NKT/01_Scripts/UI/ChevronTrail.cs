using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>오른쪽을 가리키는 화살 무늬의 줄. 빛이 화살을 따라 달려가 가운데로 눈을 이끈다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ChevronTrail : MaskableGraphic
    {
        private const float Feather = 1f;

        [SerializeField, Min(1), Tooltip("화살의 수")] private int count = 6;
        [SerializeField, Min(1f), Tooltip("화살의 굵기(px)")] private float width = 13f;
        [SerializeField, Tooltip("가운데가 앞으로 튀어나온 길이(px)")] private float point = 17f;
        [SerializeField, Range(0f, 1f), Tooltip("빛이 닿지 않은 화살의 진하기")] private float dim = 0.4f;
        [SerializeField, Min(0f), Tooltip("빛이 1초에 지나가는 화살의 수")] private float speed = 14f;

        private float phase;

        private void Update()
        {
            if (!Application.isPlaying) return;
            phase += speed * Time.deltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float step = count > 1 ? (rect.width - width - point) / (count - 1) : 0f;
            for (int i = 0; i < count; i++)
            {
                // 빛이 앞장서고 지나간 자리는 천천히 어두워진다. 가운데에서 먼 화살일수록 옅다.
                float behind = Mathf.Repeat(phase - i, count + 2f);
                Color tint = color;
                tint.a *= Mathf.Lerp(dim, 1f, Mathf.Clamp01(1f - behind / 3f)) * Mathf.Lerp(0.45f, 1f, (i + 1f) / count);
                AddChevron(vh, rect, rect.xMin + step * i, tint);
            }
        }

        private void AddChevron(VertexHelper vh, Rect rect, float x, Color tint)
        {
            Color clear = tint;
            clear.a = 0f;
            int first = vh.currentVertCount;
            for (int row = 0; row < 3; row++)
            {
                float y = Mathf.Lerp(rect.yMin, rect.yMax, row * 0.5f);
                float shift = x + (row == 1 ? point : 0f);
                vh.AddVert(new Vector3(shift - Feather, y), clear, Vector2.zero);
                vh.AddVert(new Vector3(shift, y), tint, Vector2.zero);
                vh.AddVert(new Vector3(shift + width, y), tint, Vector2.zero);
                vh.AddVert(new Vector3(shift + width + Feather, y), clear, Vector2.zero);
            }
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 3; i++)
                {
                    int a = first + row * 4 + i;
                    vh.AddTriangle(a, a + 4, a + 5);
                    vh.AddTriangle(a, a + 5, a + 1);
                }
        }
    }
}
