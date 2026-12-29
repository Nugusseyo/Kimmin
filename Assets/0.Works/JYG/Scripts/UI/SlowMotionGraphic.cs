using System.Collections.Generic;
using JCJ;
using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    /// <summary>
    /// 슬로우 모션 동안 화면 가장자리에 조준점을 향해 모이는 가는 선과, 조준점에서 천천히 퍼져 나가는 물결을 그린다.
    /// 조준점 둘레는 비워 두어 적을 가리지 않는다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SlowMotionGraphic : MaskableGraphic
    {
        [Header("가장자리의 선 (1080p 기준 픽셀)")]
        [SerializeField, Min(0)] private int lineCount = 46;
        [SerializeField, Min(0f)] private float minLength = 60f;
        [SerializeField, Min(0f)] private float maxLength = 210f;
        [SerializeField, Min(0f)] private float lineWidth = 7f;
        [Tooltip("1초에 길이가 흔들리는 횟수. 느릴수록 시간이 늘어진 느낌이 난다")]
        [SerializeField, Min(0f)] private float lineRate = 0.35f;

        [Header("퍼지는 물결 (1080p 기준 픽셀)")]
        [SerializeField, Min(0)] private int rippleCount = 3;
        [Tooltip("물결이 나타나기 시작하는 반지름. 조준경보다 커야 한다")]
        [SerializeField, Min(0f)] private float rippleStart = 230f;
        [SerializeField, Min(0f)] private float rippleEnd = 900f;
        [SerializeField, Min(0f)] private float rippleSpeed = 150f;
        [SerializeField, Min(0f)] private float rippleWidth = 2.5f;
        [SerializeField, Range(0f, 1f)] private float rippleAlpha = 0.3f;

        private readonly List<Vector2> _points = new();
        private float _amount;
        private float _time;

        /// <summary>느려진 정도(0~1)만큼 진하게 그린다. 0이면 그리지 않는다.</summary>
        public void Show(float amount)
        {
            if (amount > 0f && _amount <= 0f) _time = 0f;
            _amount = amount;
            enabled = amount > 0f;
        }

        /// <summary>조준점을 가운데로 옮기고 다음 모습을 그린다.</summary>
        public void Follow(Vector2 screenPosition)
        {
            transform.position = screenPosition;
            _time += Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_amount <= 0f) return;

            float pixel = Screen.height / 1080f / canvas.scaleFactor;
            Vector2 center = transform.position;
            Vector2 min = -center / canvas.scaleFactor;
            Vector2 max = min + new Vector2(Screen.width, Screen.height) / canvas.scaleFactor;
            AddLines(vh, min, max, pixel);
            AddRipples(vh, pixel);
        }

        private void AddLines(VertexHelper vh, Vector2 min, Vector2 max, float pixel)
        {
            for (int i = 0; i < lineCount; i++)
            {
                Vector2 direction = UiShape.Direction((i + 0.8f * Noise(i, 0)) * 360f / lineCount);
                float edge = Mathf.Min(DistanceTo(direction.x, min.x, max.x), DistanceTo(direction.y, min.y, max.y));
                float sway = 0.5f + 0.5f * Mathf.Sin((_time * lineRate + Noise(i, 1)) * 2f * Mathf.PI);
                float length = Mathf.Lerp(minLength, maxLength, Noise(i, 2)) * (0.7f + 0.3f * sway) * _amount * pixel;
                Vector2 side = Vector2.Perpendicular(direction) * (lineWidth * (0.4f + 0.6f * Noise(i, 3)) * pixel);
                Vector2 root = direction * (edge + 4f * pixel);

                _points.Clear();
                _points.Add(root - side);
                _points.Add(root + side);
                _points.Add(direction * Mathf.Max(0f, edge - length));
                UiShape.AddConvex(vh, _points, WithAlpha(_amount));
            }
        }

        private void AddRipples(VertexHelper vh, float pixel)
        {
            float range = rippleEnd - rippleStart;
            for (int i = 0; i < rippleCount; i++)
            {
                float along = Mathf.Repeat(_time * rippleSpeed / range + (float)i / rippleCount, 1f);
                // 가운데와 끝에서 옅어져 갑자기 나타나거나 끊기지 않는다.
                float alpha = Mathf.Sin(along * Mathf.PI) * rippleAlpha * _amount;
                UiShape.AddArc(vh, (rippleStart + range * along) * pixel, rippleWidth * 0.5f * pixel, 0f, 360f, WithAlpha(alpha));
            }
        }

        private Color WithAlpha(float alpha)
        {
            Color tint = color;
            tint.a *= alpha;
            return tint;
        }

        private static float DistanceTo(float direction, float min, float max)
        {
            if (Mathf.Abs(direction) < 0.0001f) return float.MaxValue;
            return Mathf.Max(0f, (direction > 0f ? max : min) / direction);
        }

        // 선마다 늘 같은 값이 나오는 0~1 사이의 난수.
        private static float Noise(int index, int kind) => Mathf.Repeat(Mathf.Sin(index * 12.9898f + kind * 78.233f) * 43758.5453f, 1f);
    }
}
