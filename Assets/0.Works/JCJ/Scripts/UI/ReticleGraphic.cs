using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>
    /// 조준 마커 모양을 이미지 없이 메시로 그린다. 크기가 바뀌어도 선 두께와 선명도가 유지된다.
    /// 무엇을 언제 보여줄지는 WeakPointMarker가 정한다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ReticleGraphic : MaskableGraphic
    {
        [SerializeField, Range(1, 8)] private int segments = 4;
        [SerializeField, Range(10, 90)] private float segmentDegrees = 58f;
        [SerializeField, Min(0.5f)] private float ringWidth = 4f;
        [SerializeField, Min(0.5f)] private float tickWidth = 3f;
        [SerializeField, Min(0.5f)] private float gaugeWidth = 4f;
        [SerializeField, Min(0)] private float gaugeGap = 8f;
        [SerializeField, Min(0)] private float dotRadius = 4f;
        [SerializeField, Min(0)] private float outlineWidth = 1.5f;
        [SerializeField] private Color outlineColor = new Color(0f, 0f, 0f, 0.55f);
        [Tooltip("붉은 적 위에서도 마커가 묻히지 않게 까는 바탕")]
        [SerializeField] private Color backdropColor = new Color(0.05f, 0.02f, 0.04f, 0.6f);
        [SerializeField] private Color gaugeColor = Color.white;
        [SerializeField] private Color gaugeBackground = new Color(0f, 0f, 0f, 0.5f);

        private float radius = 40f;
        private float spin;
        private float gauge = -1f;
        private float lineScale = 1f;

        /// <param name="ringRadius">고리 반지름(픽셀)</param>
        /// <param name="spinDegrees">바깥 고리 회전각</param>
        /// <param name="gaugeRatio">남은 내구도 0~1. 음수면 게이지를 숨긴다</param>
        /// <param name="scale">해상도에 따른 선 두께 배율</param>
        public void SetShape(float ringRadius, float spinDegrees, float gaugeRatio, float scale, Color tint)
        {
            radius = ringRadius;
            spin = spinDegrees;
            gauge = gaugeRatio;
            lineScale = scale;
            color = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            DrawBackdrop(vh);
            if (outlineWidth > 0f) DrawReticle(vh, outlineColor, outlineWidth * lineScale);
            if (gauge >= 0f) DrawGauge(vh);
            DrawReticle(vh, Color.white, 0f);
        }

        private void DrawReticle(VertexHelper vh, Color tint, float expand)
        {
            tint = expand > 0f ? WithAlpha(tint) : color;

            var step = 360f / segments;
            var ring = ringWidth * lineScale * 0.5f + expand;
            for (var i = 0; i < segments; i++)
                UiShape.AddArc(vh, radius, ring, spin + i * step - segmentDegrees * 0.5f, segmentDegrees, tint);

            var tick = tickWidth * lineScale * 0.5f + expand;
            for (var i = 0; i < 4; i++)
            {
                var direction = UiShape.Direction(i * 90f);
                UiShape.AddLine(vh, direction * (radius * 0.45f - expand), direction * (radius * 0.75f + expand), tick, tint);
            }

            UiShape.AddDiamond(vh, dotRadius * lineScale + expand, tint);
        }

        private void DrawBackdrop(VertexHelper vh)
        {
            var half = (radius + ringWidth * lineScale * 0.5f + outlineWidth * lineScale) * 0.5f;
            UiShape.AddArc(vh, half, half, 0f, 360f, WithAlpha(backdropColor));
        }

        private void DrawGauge(VertexHelper vh)
        {
            var distance = radius + gaugeGap * lineScale;
            var half = gaugeWidth * lineScale * 0.5f;
            UiShape.AddArc(vh, distance, half + lineScale, 0f, 360f, WithAlpha(gaugeBackground));
            // 위쪽에서 시작해 시계 방향으로 줄어든다.
            if (gauge > 0f) UiShape.AddArc(vh, distance, half, 90f - 360f * gauge, 360f * gauge, WithAlpha(gaugeColor));
        }

        private Color WithAlpha(Color source)
        {
            source.a *= color.a;
            return source;
        }
    }
}
