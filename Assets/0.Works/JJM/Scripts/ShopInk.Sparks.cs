using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JJM.Shop
{
    public sealed partial class ShopInk
    {
        struct Burst
        {
            public int slot;
            public float age;
        }

        [SerializeField, Range(.2f,.8f)] float sparkleDuration = .46f;
        readonly List<Burst> bursts = new List<Burst>(5);

        public void Celebrate(int level)
        {
            if (level < 1 || level > filled || level > steps) return;
            bursts.Add(new Burst { slot = level - 1 });
            SetVerticesDirty();
        }

        public void ClearSparks()
        {
            if (bursts.Count == 0) return;
            bursts.Clear();
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            bursts.Clear();
            base.OnDisable();
        }

        void Update() => AdvanceSparks(Time.unscaledDeltaTime);

        void AdvanceSparks(float dt)
        {
            if (bursts.Count == 0) return;
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var b = bursts[i];
                b.age += dt;
                if (b.age >= sparkleDuration) bursts.RemoveAt(i);
                else bursts[i] = b;
            }
            SetVerticesDirty();
        }

        void DrawSparks(VertexHelper mesh, Rect rect, float pitch, float radius)
        {
            foreach (var b in bursts)
            {
                var origin = new Vector2(rect.xMin + (b.slot + .5f) * pitch, rect.center.y);
                float t = Mathf.Clamp01(b.age / Mathf.Max(.01f, sparkleDuration));
                for (int j = 0; j < 14; j++)
                {
                    float life = Mathf.Min(1, t * (1 + j % 4 * .12f));
                    if (life >= 1) continue;
                    float angle = j * 2.39996f + b.slot * .71f;
                    var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    float travel = 1 - Mathf.Pow(1 - life, 3);
                    var pos = origin + dir * radius * (.65f + travel * (1.35f + j % 5 * .34f));
                    pos.y += radius * (.95f * travel - life * life);
                    Color tint = j % 3 == 0 ? Color.white : new Color(1,.79f,.15f);
                    tint.a = 1 - Mathf.SmoothStep(0,1,life);
                    bool star = j % 3 == 0;
                    float size = radius * (star ? .62f : .45f) * (1 - life * life);
                    int first = mesh.currentVertCount;
                    mesh.AddVert(pos,tint,Vector2.zero);
                    int n = star ? 8 : 4;
                    for (int k = 0; k < n; k++)
                    {
                        float a = k * 2 * Mathf.PI / n + (star ? life * 1.2f : angle);
                        float length = k % 2 == 0 ? size : size * .27f;
                        mesh.AddVert(pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * length, tint, Vector2.zero);
                        mesh.AddTriangle(first, first + (k+1)%n + 1, first+k+1);
                    }
                }
            }
        }
    }
}
