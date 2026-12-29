using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>
    /// 칸을 가득 채워 되풀이하는 빗금. 그림 없이 그린다. 기울기를 0으로 두면 점선이 되고,
    /// 간격을 화면보다 넓게, 가장자리를 부드럽게 두면 훑고 지나가는 빛 한 줄기가 된다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class HazardStripes : MaskableGraphic
    {
        [SerializeField, Min(1f), Tooltip("빗금 하나의 폭(px)")] private float width = 16f;
        [SerializeField, Min(1f), Tooltip("빗금 사이의 간격(px)")] private float gap = 12f;
        [SerializeField, Tooltip("위쪽이 오른쪽으로 기운 정도(px)")] private float slant = 12f;
        [SerializeField, Min(0f), Tooltip("가장자리가 투명해지는 폭(px). 캔버스에는 안티에일리어싱이 없어 1은 있어야 매끈하다")]
        private float softness = 1f;

        private float offset;

        /// <summary>빗금이 옆으로 흘러간 거리(px).</summary>
        public float Offset
        {
            get => offset;
            set
            {
                offset = Mathf.Repeat(value, width + gap);
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Color clear = color;
            clear.a = 0f;
            float step = width + gap;
            float reach = Mathf.Abs(slant) + softness;
            for (float x = rect.xMin - reach - step + offset; x < rect.xMax + reach; x += step)
            {
                int first = vh.currentVertCount;
                AddEdge(vh, rect, x - softness, clear);
                AddEdge(vh, rect, x, color);
                AddEdge(vh, rect, x + width, color);
                AddEdge(vh, rect, x + width + softness, clear);
                for (int i = 0; i < 3; i++)
                {
                    int a = first + i * 2;
                    vh.AddTriangle(a, a + 1, a + 3);
                    vh.AddTriangle(a, a + 3, a + 2);
                }
            }
        }

        private void AddEdge(VertexHelper vh, Rect rect, float x, Color tint)
        {
            vh.AddVert(new Vector3(x, rect.yMin), tint, Vector2.zero);
            vh.AddVert(new Vector3(x + slant, rect.yMax), tint, Vector2.zero);
        }
    }
}
