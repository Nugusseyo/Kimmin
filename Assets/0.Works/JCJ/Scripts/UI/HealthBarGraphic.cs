using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>체력바 모양. 깎인 만큼 잔상이 남았다가 뒤늦게 줄어든다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HealthBarGraphic : MaskableGraphic
    {
        [SerializeField] internal Color trailColor = new Color(1f, 0.95f, 0.8f);
        [SerializeField] internal Color backgroundColor = new Color(0.05f, 0.04f, 0.06f, 0.75f);
        [SerializeField, Min(0)] internal float border = 2f;
        [Tooltip("테두리 바깥에 한 번 더 두르는 색. 투명하면 그리지 않는다")]
        [SerializeField] internal Color frameColor = Color.clear;
        [SerializeField, Min(0)] private float frame = 3f;
        [Tooltip("위쪽을 오른쪽으로 기울이는 정도(픽셀)")]
        [SerializeField] internal float skew;
        [SerializeField, Min(0)] private float trailDelay = 0.25f;
        [SerializeField, Min(0.1f)] private float trailSpeed = 1.2f;

        private Vector2 size = new Vector2(80f, 8f);
        private float ratio = 1f;
        private float trail = 1f;
        private float delay;

        internal void ResetTo(float value)
        {
            ratio = trail = value;
            delay = 0f;
            SetVerticesDirty();
        }

        internal void Tick(float value, Vector2 pixelSize, float deltaTime)
        {
            if (value < ratio) delay = trailDelay;
            var previousTrail = trail;
            delay -= deltaTime;
            if (delay <= 0f) trail = Mathf.MoveTowards(trail, value, trailSpeed * deltaTime);
            trail = Mathf.Max(trail, value);

            if (Mathf.Approximately(value, ratio) && Mathf.Approximately(trail, previousTrail) && size == pixelSize)
                return;
            ratio = value;
            size = pixelSize;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var half = size * 0.5f;
            var outer = border + frame;
            if (frameColor.a > 0f) AddQuad(vh, -half.x - outer, half.x + outer, half.y + outer, frameColor);
            AddQuad(vh, -half.x - border, half.x + border, half.y + border, backgroundColor);
            AddQuad(vh, -half.x, -half.x + size.x * trail, half.y, trailColor);
            AddQuad(vh, -half.x, -half.x + size.x * ratio, half.y, color);
        }

        private void AddQuad(VertexHelper vh, float left, float right, float halfHeight, Color tint)
        {
            if (right <= left) return;
            var offset = skew * halfHeight / Mathf.Max(1f, size.y);
            var first = vh.currentVertCount;
            vh.AddVert(new Vector3(left - offset, -halfHeight), tint, Vector4.zero);
            vh.AddVert(new Vector3(left + offset, halfHeight), tint, Vector4.zero);
            vh.AddVert(new Vector3(right + offset, halfHeight), tint, Vector4.zero);
            vh.AddVert(new Vector3(right - offset, -halfHeight), tint, Vector4.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
