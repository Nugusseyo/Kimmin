using UnityEngine;
using UnityEngine.UI;

namespace JJM.Shop
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed partial class ShopInk : MaskableGraphic
    {
        public int steps = 5;
        public int filled;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            int count = Mathf.Clamp(steps, 1, 50);
            float pitch = rect.width / count;
            float radius = Mathf.Min(pitch, rect.height) * .47f;
            for (int i = 0; i < count; i++)
            {
                var center = new Vector2(rect.xMin + (i + .5f) * pitch, rect.center.y);
                Color32 tint = Color.white;
                int start = mesh.currentVertCount;
                float inner = i < filled ? 0f : .69f;
                for (int j = 0; j < 10; j++)
                {
                    float a = j * Mathf.PI / 5;
                    float r = j % 2 == 0 ? radius : radius * .55f;
                    var offset = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r;
                    mesh.AddVert(center + offset, tint, Vector2.zero);
                    mesh.AddVert(center + offset * inner, tint, Vector2.zero);
                }
                for (int j = 0; j < 10; j++)
                {
                    int a = start + j * 2;
                    int b = start + (j + 1) % 10 * 2;
                    mesh.AddTriangle(a, b, a + 1);
                    if (inner > 0) mesh.AddTriangle(b, b + 1, a + 1);
                }
            }
            DrawSparks(mesh, rect, pitch, radius);
        }
    }
}

