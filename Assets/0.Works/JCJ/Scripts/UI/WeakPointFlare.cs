using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>
    /// 보스가 약점을 열었을 때 쏘라고 알리는 표시. 보스 약점에서는 WeakPointMarker의 기본 마커 대신 나온다.
    /// 테두리 없는 + 모양 광원이 박자에 맞춰 번쩍이고, 과녁의 원이 그 자리로 모인다.
    /// 길이는 모두 마커 반지름에 대한 배율이라 약점 크기를 따라간다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WeakPointFlare : MaskableGraphic
    {
        [Header("색")]
        [SerializeField] private Color coreColor = new Color(1f, 0.94f, 0.92f);
        [SerializeField] private Color lightColor = new Color(1f, 0.04f, 0.08f);
        [Tooltip("조준했을 때의 빛과 과녁 색")]
        [SerializeField] private Color aimedColor = new Color(1f, 0.42f, 0.36f);
        [Header("박자 (초)")]
        [Tooltip("약점이 막 열렸을 때 한 번 번쩍이는 간격")]
        [SerializeField, Min(0.1f)] private float beatTime = 0.9f;
        [Tooltip("부서지기 직전의 간격. 내구도가 줄수록 이 값에 가까워진다")]
        [SerializeField, Min(0.1f)] private float lastBeatTime = 0.4f;
        [Header("광원 (반지름 배율)")]
        [SerializeField, Min(0)] private float rayLength = 2.1f;
        [Tooltip("번쩍일 때 더 길어지는 양")]
        [SerializeField, Min(0)] private float rayPulse = 1.1f;
        [SerializeField, Min(0)] private float rayWaist = 0.42f;
        [Tooltip("약점이 열리는 순간 더 길어지는 양")]
        [SerializeField, Min(0)] private float openingBurst = 3f;
        [SerializeField, Min(0)] private float glowSize = 1.4f;
        [SerializeField, Range(0, 1)] private float glowStrength = 0.6f;
        [Header("과녁 (반지름 배율)")]
        [Tooltip("남은 내구도를 보여 주는 고리")]
        [SerializeField, Min(0)] private float gaugeDistance = 1.3f;
        [Tooltip("원이 모이기 시작하는 거리")]
        [SerializeField, Min(1)] private float ringStart = 2.6f;
        [SerializeField, Range(1, 4)] private int ringCount = 2;
        [Tooltip("과녁 선 두께(1080p 기준 픽셀)")]
        [SerializeField, Min(0.5f)] private float lineWidth = 4.5f;
        [SerializeField] private float spinSpeed = 50f;
        [SerializeField] private float aimedSpinSpeed = 200f;

        private float phase;
        private float spin;
        private FlareState state;
        private Color tint;

        internal void Begin()
        {
            phase = spin = 0f;
            enabled = false;
        }

        internal void Show(in FlareState value, float deltaTime)
        {
            state = value;
            var beat = Mathf.Lerp(lastBeatTime, beatTime, state.Remaining);
            phase = Mathf.Repeat(phase + deltaTime / beat, 1f);
            spin = Mathf.Repeat(spin + Mathf.Lerp(spinSpeed, aimedSpinSpeed, state.Aimed) * deltaTime, 360f);
            tint = Color.Lerp(lightColor, aimedColor, state.Aimed);
            enabled = state.Alpha > 0.01f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (state.Breaking > 0f)
            {
                DrawBreak(vh);
                return;
            }
            // 원이 다 모이는 순간 번쩍이고 천천히 잦아든다.
            var flash = Mathf.Max((1f - phase) * (1f - phase), state.Hit);
            DrawTarget(vh, flash);
            // 조준한 뒤에는 조준점이 보이게 줄인다.
            DrawLight(vh, (rayLength + rayPulse * flash + openingBurst * state.Opening) * Mathf.Lerp(1f, 0.7f, state.Aimed),
                0.65f + 0.35f * flash);
        }

        private void DrawLight(VertexHelper vh, float length, float strength)
        {
            var size = state.Radius;
            UiShape.AddGlow(vh, size * glowSize * (0.7f + 0.3f * length / rayLength), Fade(tint, glowStrength * strength));
            // 넓고 옅은 빛 위에 가늘고 진한 빛을 겹쳐 가운데로 갈수록 하얗게 탄다.
            UiShape.AddLightCross(vh, size * length, size * rayWaist * 1.6f, Fade(tint, strength));
            UiShape.AddLightCross(vh, size * length, size * rayWaist * 0.6f, Fade(tint, 1f));
            UiShape.AddLightCross(vh, size * length * 0.75f, size * rayWaist, Fade(coreColor, 1f));
            UiShape.AddLightCross(vh, size * length * 0.9f, size * rayWaist * 0.4f, Fade(coreColor, 1f));
            UiShape.AddGlow(vh, size * rayWaist * (1.2f + 0.6f * strength), Fade(coreColor, 1f));
        }

        private void DrawTarget(VertexHelper vh, float flash)
        {
            // 조준하면 과녁이 조여진다.
            var size = state.Radius * Mathf.Lerp(1f, 0.85f, state.Aimed) * (1f + state.Opening);
            for (var i = 0; i < 3; i++) AddRing(vh, size, spin + i * 120f, 70f, 0.6f + 0.4f * flash);

            var gauge = size * gaugeDistance;
            AddRing(vh, gauge, 0f, 360f, 0.25f);
            // 위쪽에서 시작해 시계 방향으로 줄어든다.
            if (state.Remaining > 0f) AddRing(vh, gauge, 90f - 360f * state.Remaining, 360f * state.Remaining, 0.9f);

            for (var i = 0; i < ringCount; i++)
            {
                var life = Mathf.Repeat(phase + (float)i / ringCount, 1f);
                var distance = Mathf.Lerp(ringStart, 0.35f, life * life);
                AddRing(vh, state.Radius * distance, 0f, 360f, Mathf.Sin(life * Mathf.PI) * 0.9f);
            }
        }

        private void AddRing(VertexHelper vh, float distance, float start, float sweep, float alpha)
        {
            var width = lineWidth * state.Scale;
            UiShape.AddLightArc(vh, distance, width * 3f, start, sweep, Fade(tint, alpha * 0.45f));
            UiShape.AddLightArc(vh, distance, width, start, sweep, Fade(Color.Lerp(tint, coreColor, 0.2f), alpha));
        }

        private void DrawBreak(VertexHelper vh)
        {
            var left = 1f - state.Breaking;
            var opened = 1f - left * left;
            AddRing(vh, state.Radius * Mathf.Lerp(0.8f, 3f, opened), 0f, 360f, left);
            AddRing(vh, state.Radius * Mathf.Lerp(0.5f, 2f, opened), 0f, 360f, left);
            DrawLight(vh, 4f * left, left);
        }

        private Color Fade(Color source, float alpha)
        {
            source.a *= alpha * state.Alpha;
            return source;
        }
    }

    /// <summary>강조 표시가 그릴 이번 프레임의 상태. 비율은 모두 0~1이다.</summary>
    internal struct FlareState
    {
        /// <summary>마커 반지름(픽셀)</summary>
        public float Radius;
        /// <summary>해상도에 따른 선 두께 배율</summary>
        public float Scale;
        public float Alpha;
        /// <summary>남은 내구도</summary>
        public float Remaining;
        /// <summary>막 열렸을 때 1, 다 열리면 0</summary>
        public float Opening;
        public float Aimed;
        public float Hit;
        /// <summary>부서지는 연출의 진행. 부서지지 않았으면 0</summary>
        public float Breaking;
    }
}
