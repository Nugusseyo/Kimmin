using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>조준점에 잠깐 나타나는 X자 히트 마커. 연속으로 맞으면 처음부터 다시 재생한다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HitMarkerGraphic : MaskableGraphic
    {
        [SerializeField] private Color hitColor = Color.white;
        [SerializeField] private Color finishColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField, Min(0.01f)] private float duration = 0.18f;
        [SerializeField, Min(0.01f)] private float finishDuration = 0.35f;
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(0)] private float gap = 46f;
        [SerializeField, Min(1)] private float length = 20f;
        [SerializeField, Min(0.5f)] private float width = 5f;
        [SerializeField, Min(0)] private float outlineWidth = 1.5f;
        [SerializeField, Min(1)] private float finishScale = 1.3f;

        private float remaining;
        private float total = 1f;
        private float lineScale = 1f;
        private bool finishing;

        internal void Play(bool finish)
        {
            // 파괴/처치 연출은 뒤따라온 일반 명중이 덮어쓰지 못하게 한다.
            if (finishing && remaining > 0f && !finish) return;
            finishing = finish;
            total = remaining = finish ? finishDuration : duration;
        }

        internal void Stop()
        {
            remaining = 0f;
            enabled = false;
        }

        internal void Tick(Vector2 screen, float resolution, float deltaTime)
        {
            if (remaining <= 0f)
            {
                enabled = false;
                return;
            }

            transform.position = screen;
            lineScale = resolution;
            var tint = finishing ? finishColor : hitColor;
            tint.a *= Mathf.Clamp01(remaining / total * 2f);
            color = tint;
            enabled = true;
            SetVerticesDirty();
            remaining -= deltaTime;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            // 약점 마커 고리와 겹치지 않게 바깥에 그린다. 벌어진 상태에서 시작해 안쪽으로 조여든다.
            var progress = Mathf.Clamp01(remaining / total);
            var scale = lineScale * (finishing ? finishScale : 1f);
            var start = (gap + 8f * progress * progress) * scale;
            var end = start + length * scale;
            var half = width * lineScale * 0.5f;
            var outline = outlineWidth * lineScale;
            for (var i = 0; i < 4; i++)
            {
                var direction = UiShape.Direction(45f + i * 90f);
                UiShape.AddLine(vh, direction * (start - outline), direction * (end + outline), half + outline,
                    new Color(0f, 0f, 0f, 0.6f * color.a));
                UiShape.AddLine(vh, direction * start, direction * end, half, color);
            }
        }
    }
}
