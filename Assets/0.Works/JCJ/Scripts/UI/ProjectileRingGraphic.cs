using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>투사체 하나의 위험 표시.</summary>
    internal readonly struct WarningRing
    {
        public readonly Vector2 Center;
        public readonly float Radius;
        /// <summary>표시를 시작하면 0, 맞는 순간 1.</summary>
        public readonly float Danger;
        /// <summary>남은 체력 0~1. 한 발이면 떨어지는 투사체는 음수.</summary>
        public readonly float Health;

        public WarningRing(Vector2 center, float radius, float danger, float health)
        {
            Center = center;
            Radius = radius;
            Danger = danger;
            Health = health;
        }
    }

    /// <summary>
    /// 위험 표시를 한 메시로 그린다. 끊긴 고리는 쏠 수 있다는 뜻이고,
    /// 바깥 원이 조여들어 고리에 닿으면 맞는다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ProjectileRingGraphic : MaskableGraphic
    {
        private const float SegmentDegrees = 50f;

        [SerializeField] private Color safeColor = new Color(1f, 0.86f, 0.25f);
        [SerializeField] private Color dangerColor = new Color(1f, 0.18f, 0.12f);
        [SerializeField] private Color outlineColor = new Color(0.05f, 0.02f, 0.04f, 0.6f);
        [SerializeField] private Color healthColor = Color.white;
        [Header("1080p 기준 픽셀")]
        [Tooltip("조여들기 시작할 때 고리와의 간격")]
        [SerializeField, Min(0)] private float closingGap = 60f;
        [SerializeField, Min(0.5f)] private float lineWidth = 4f;
        [SerializeField, Min(0)] private float outlineWidth = 1.5f;
        [SerializeField, Min(0)] private float healthGap = 9f;

        private readonly List<WarningRing> rings = new List<WarningRing>();
        private float lineScale = 1f;

        internal IReadOnlyList<WarningRing> Rings => rings;

        internal void Clear()
        {
            if (rings.Count == 0) return;
            rings.Clear();
            SetVerticesDirty();
        }

        internal void Add(in WarningRing ring, float scale)
        {
            rings.Add(ring);
            lineScale = scale;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var ring in rings)
            {
                var first = vh.currentVertCount;
                Draw(vh, ring, outlineWidth, outlineColor);
                if (ring.Health >= 0f) DrawHealth(vh, ring);
                Draw(vh, ring, 0f, Color.Lerp(safeColor, dangerColor, ring.Danger));
                Move(vh, first, ring);
            }
        }

        private void Draw(VertexHelper vh, in WarningRing ring, float expand, Color tint)
        {
            var half = (lineWidth * (0.5f + 0.3f * ring.Danger) + expand) * lineScale;
            for (var i = 0; i < 4; i++)
                UiShape.AddArc(vh, ring.Radius, half, i * 90f - SegmentDegrees * 0.5f, SegmentDegrees, tint);
            var distance = ring.Radius + closingGap * (1f - ring.Danger) * lineScale;
            UiShape.AddArc(vh, distance, half * 0.7f, 0f, 360f, tint);
        }

        private void DrawHealth(VertexHelper vh, in WarningRing ring)
        {
            var distance = ring.Radius - healthGap * lineScale;
            var half = lineWidth * 0.6f * lineScale;
            UiShape.AddArc(vh, distance, half + lineScale, 0f, 360f, outlineColor);
            // 위쪽에서 시작해 시계 방향으로 줄어든다.
            if (ring.Health > 0f)
                UiShape.AddArc(vh, distance, half, 90f - 360f * ring.Health, 360f * ring.Health, healthColor);
        }

        // 원점에 그린 모양을 투사체 위치로 옮긴다. 멀 때는 옅게 시작한다.
        private void Move(VertexHelper vh, int first, in WarningRing ring)
        {
            var offset = (Vector3)ring.Center - rectTransform.position;
            var alpha = Mathf.Clamp01(0.25f + ring.Danger * 3f);
            var vertex = new UIVertex();
            for (var i = first; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                vertex.position += offset;
                vertex.color.a = (byte)(vertex.color.a * alpha);
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
