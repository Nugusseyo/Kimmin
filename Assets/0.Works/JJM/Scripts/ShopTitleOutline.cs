using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JJM.Shop
{
    [RequireComponent(typeof(Text))]
    [DisallowMultipleComponent]
    public sealed class ShopTitleOutline : Shadow
    {
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount == 0) return;
            var vertices = new List<UIVertex>();
            mesh.GetUIVertexStream(vertices);
            int count = vertices.Count;
            vertices.Capacity = count * 33;
            // Fill the inside of the stroke as well as its rounded outer edge.
            void Ring(int samples, float radius)
            {
                for (int i = 0; i < samples; i++)
                {
                    float angle = i * 2f * Mathf.PI / samples;
                    int end = vertices.Count;
                    ApplyShadowZeroAlloc(vertices, effectColor, end - count, end,
                        Mathf.Cos(angle) * radius * Mathf.Abs(effectDistance.x),
                        Mathf.Sin(angle) * radius * Mathf.Abs(effectDistance.y));
                }
            }
            Ring(24, 1f);
            Ring(8, .5f);
            mesh.Clear();
            mesh.AddUIVertexTriangleStream(vertices);
        }
    }
}
