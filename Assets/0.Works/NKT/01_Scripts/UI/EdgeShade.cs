using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>위쪽이 짙고 아래로 갈수록 사라지는 그늘. 띠가 바탕 위에 떠 있는 것처럼 보이게 한다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class EdgeShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Color clear = color;
            clear.a = 0f;
            vh.AddVert(new Vector3(rect.xMin, rect.yMin), clear, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), color, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMin), clear, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }
}
