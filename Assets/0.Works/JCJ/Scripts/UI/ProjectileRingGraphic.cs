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

    /// <summary>투사체 과녁을 조준하는 표시.</summary>
    internal readonly struct TargetCross
    {
        public readonly Vector2 Center;
        /// <summary>화면에 보이는 과녁의 반지름.</summary>
        public readonly float Radius;
        /// <summary>0이면 과녁을 물고 1이면 가장 벌어진다.</summary>
        public readonly float Spread;

        public TargetCross(Vector2 center, float radius, float spread)
        {
            Center = center;
            Radius = radius;
            Spread = spread;
        }
    }

    /// <summary>
    /// 날아오는 투사체의 위험 표시를 한 메시로 그린다.
    /// 과녁에는 빛을 깔고 화살촉 네 개가 조준하듯 물었다 놓으며, 가까워지면 초승달 고리가 돌면서 조여든다.
    /// 초승달이 안쪽 원에 닿으면 맞는다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ProjectileRingGraphic : MaskableGraphic
    {
        [SerializeField] private Color safeColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private Color dangerColor = new Color(1f, 0.1f, 0.1f);
        [SerializeField] private Color outlineColor = new Color(0.05f, 0.02f, 0.04f, 0.8f);
        [SerializeField] private Color healthColor = Color.white;
        [Header("조여드는 고리 (1080p 기준 픽셀)")]
        [Tooltip("조여들기 시작할 때 안쪽 원과의 간격")]
        [SerializeField, Min(0)] private float closingGap = 46f;
        [Tooltip("초승달의 가장 두꺼운 곳")]
        [SerializeField, Min(0.5f)] private float lineWidth = 9f;
        [SerializeField, Min(0)] private float outlineWidth = 2f;
        [SerializeField, Min(0)] private float healthGap = 9f;
        [Tooltip("초승달 하나의 길이(도)")]
        [SerializeField, Range(10, 90)] private float crescentSweep = 62f;
        [Tooltip("조여드는 동안 도는 각도")]
        [SerializeField] private float closingTurn = 135f;
        [Tooltip("이만큼 가까워지면 깜빡이며 재촉한다(0~1)")]
        [SerializeField, Range(0, 1)] private float urgentFrom = 0.7f;
        [Header("과녁을 문 화살촉 (과녁 반지름 대비)")]
        [SerializeField] private Color markColor = new Color(1f, 0.93f, 0.45f);
        [SerializeField, Min(0)] private float markNear = 0.7f;
        [SerializeField, Min(0)] private float markFar = 1.25f;
        [SerializeField, Min(0.01f)] private float markLength = 0.85f;
        [SerializeField, Min(0.01f)] private float markWidth = 0.62f;
        [Tooltip("멀어도 보이게 하는 최소 과녁 반지름(1080p 기준 픽셀)")]
        [SerializeField, Min(1)] private float markMinRadius = 13f;
        [Header("과녁의 빛 (과녁 반지름 대비)")]
        [SerializeField] private Color lightColor = new Color(1f, 0.16f, 0.3f);
        [SerializeField, Range(0, 1)] private float glowStrength = 0.5f;
        [SerializeField, Min(0)] private float glowSize = 0.8f;
        [SerializeField, Min(0)] private float rayLength = 3.2f;
        [Tooltip("화살촉이 과녁을 무는 순간 더 길어지는 양")]
        [SerializeField, Min(0)] private float rayPulse = 1.2f;

        private readonly List<WarningRing> rings = new List<WarningRing>();
        private readonly List<TargetCross> crosses = new List<TargetCross>();
        private float lineScale = 1f;

        internal IReadOnlyList<WarningRing> Rings => rings;
        internal IReadOnlyList<TargetCross> Crosses => crosses;

        internal void Clear()
        {
            if (rings.Count == 0 && crosses.Count == 0) return;
            rings.Clear();
            crosses.Clear();
            SetVerticesDirty();
        }

        internal void AddCross(in TargetCross cross, float scale)
        {
            crosses.Add(cross);
            lineScale = scale;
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
            foreach (var cross in crosses)
            {
                var first = vh.currentVertCount;
                DrawMark(vh, cross);
                Shift(vh, first, cross.Center, 1f);
            }
            foreach (var ring in rings)
            {
                var first = vh.currentVertCount;
                DrawRing(vh, ring);
                // 멀 때는 옅게 시작한다.
                Shift(vh, first, ring.Center, Mathf.Clamp01(0.25f + ring.Danger * 3f));
            }
        }

        private void DrawMark(VertexHelper vh, in TargetCross cross)
        {
            var size = Mathf.Max(cross.Radius, markMinRadius * lineScale);
            // 화살촉이 다 모인 순간 가장 밝다.
            var flash = (1f - cross.Spread) * (1f - cross.Spread);
            // 과녁 그림이 가려지지 않게 빛은 가장자리에서 가장 밝고 안쪽으로 사라진다.
            UiShape.AddLightArc(vh, size * 1.45f, size * glowSize, 0f, 360f,
                Fade(lightColor, glowStrength * (0.65f + 0.35f * flash)));
            var ray = size * (rayLength + rayPulse * flash);
            UiShape.AddLightCross(vh, ray, size * 0.32f, Fade(lightColor, 0.8f));
            UiShape.AddLightCross(vh, ray * 0.85f, size * 0.14f, Fade(Color.white, 0.45f + 0.45f * flash));

            var tip = size * Mathf.Lerp(markNear, markFar, cross.Spread);
            var outline = Mathf.Max(size * 0.07f, outlineWidth * lineScale);
            for (var i = 0; i < 4; i++)
                UiShape.AddDart(vh, i * 90f, tip, size * markLength, size * markWidth * 0.5f, outline, outlineColor);
            var tint = Color.Lerp(markColor, Color.white, flash * 0.6f);
            for (var i = 0; i < 4; i++)
                UiShape.AddDart(vh, i * 90f, tip, size * markLength, size * markWidth * 0.5f, 0f, tint);
        }

        private void DrawRing(VertexHelper vh, in WarningRing ring)
        {
            var urgent = Mathf.InverseLerp(urgentFrom, 1f, ring.Danger);
            var blink = urgent > 0f ? 0.5f - 0.5f * Mathf.Cos(Time.time * Mathf.PI * 2f * 7f) : 0f;
            var tint = Color.Lerp(safeColor, dangerColor, ring.Danger);
            var line = lineWidth * lineScale;

            // 안쪽 원: 초승달이 여기에 닿으면 맞는다. 가까울수록 빛이 번진다.
            UiShape.AddLightArc(vh, ring.Radius, line * (1.2f + 0.9f * ring.Danger), 0f, 360f,
                Fade(tint, 0.35f + 0.15f * ring.Danger + 0.3f * blink));
            UiShape.AddLightArc(vh, ring.Radius, line * 0.35f, 0f, 360f, Fade(Color.Lerp(tint, Color.white, 0.5f), 0.9f));
            if (ring.Health >= 0f) DrawHealth(vh, ring);

            var distance = ring.Radius + closingGap * (1f - ring.Danger) * lineScale;
            UiShape.AddLightArc(vh, distance, line * 1.5f, 0f, 360f, Fade(tint, 0.4f));
            var turn = 45f + closingTurn * (1f - ring.Danger) * (1f - ring.Danger);
            var half = line * (0.4f + 0.15f * ring.Danger);
            DrawCrescents(vh, distance, half + outlineWidth * lineScale, turn, crescentSweep + 6f, outlineColor);
            DrawCrescents(vh, distance, half, turn, crescentSweep, Color.Lerp(tint, Color.white, blink * 0.4f));
        }

        private static void DrawCrescents(VertexHelper vh, float distance, float half, float turn, float sweep, Color tint)
        {
            for (var i = 0; i < 4; i++) UiShape.AddCrescent(vh, distance, half, turn + i * 90f - sweep * 0.5f, sweep, tint);
        }

        private static Color Fade(Color source, float alpha)
        {
            source.a *= alpha;
            return source;
        }

        private void DrawHealth(VertexHelper vh, in WarningRing ring)
        {
            var distance = ring.Radius - healthGap * lineScale;
            var half = lineWidth * 0.27f * lineScale;
            UiShape.AddArc(vh, distance, half + lineScale, 0f, 360f, outlineColor);
            // 위쪽에서 시작해 시계 방향으로 줄어든다.
            if (ring.Health > 0f)
                UiShape.AddArc(vh, distance, half, 90f - 360f * ring.Health, 360f * ring.Health, healthColor);
        }

        // 원점에 그린 모양을 투사체 위치로 옮긴다.
        private void Shift(VertexHelper vh, int first, Vector2 center, float alpha)
        {
            var offset = (Vector3)center - rectTransform.position;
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
