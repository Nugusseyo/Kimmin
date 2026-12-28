using System;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>조준점에 잠깐 나타나는 X자 히트 마커. 연속으로 맞으면 처음부터 다시 재생한다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HitMarkerGraphic : MaskableGraphic
    {
        [Serializable]
        private struct Look
        {
            public Color color;
            [Min(0.01f)] public float duration;
            [Min(0.1f)] public float scale;
        }

        [SerializeField] private Look blocked =
            new Look { color = new Color(0.7f, 0.76f, 0.85f, 0.8f), duration = 0.12f, scale = 0.95f };
        [SerializeField] private Look body =
            new Look { color = new Color(1f, 1f, 1f, 0.85f), duration = 0.12f, scale = 0.95f };
        [SerializeField] private Look weakPoint =
            new Look { color = new Color(1f, 0.85f, 0.25f), duration = 0.18f, scale = 1.05f };
        [SerializeField] private Look finish =
            new Look { color = new Color(1f, 0.25f, 0.2f), duration = 0.35f, scale = 1.3f };
        [Header("1080p 기준 픽셀")]
        [Tooltip("조준점 가운데에서 떨어진 거리. 무기 조준점(반지름 48)보다 바깥이어야 묻히지 않는다")]
        [SerializeField, Min(0)] private float gap = 55f;
        [SerializeField, Min(1)] private float length = 20f;
        [SerializeField, Min(0.5f)] private float width = 5f;
        [SerializeField, Min(0)] private float outlineWidth = 1.5f;

        private Look look;
        private HitStyle style;
        private float remaining;
        private float lineScale = 1f;

        internal void Play(HitStyle hitStyle)
        {
            // 처치 연출은 뒤따라온 일반 명중이 덮어쓰지 못하게 한다.
            if (remaining > 0f && hitStyle < style) return;
            style = hitStyle;
            look = hitStyle switch
            {
                HitStyle.Blocked => blocked,
                HitStyle.Body => body,
                HitStyle.WeakPoint => weakPoint,
                _ => finish,
            };
            remaining = look.duration;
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
            var tint = look.color;
            tint.a *= Mathf.Clamp01(remaining / look.duration * 2f);
            color = tint;
            enabled = true;
            SetVerticesDirty();
            remaining -= deltaTime;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (look.duration <= 0f) return;
            // 약점 마커 고리와 겹치지 않게 바깥에 그린다. 벌어진 상태에서 시작해 안쪽으로 조여든다.
            var progress = Mathf.Clamp01(remaining / look.duration);
            var scale = lineScale * look.scale;
            var start = (gap + 8f * progress * progress) * scale;
            var end = start + length * scale;
            var half = width * scale * 0.5f;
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
