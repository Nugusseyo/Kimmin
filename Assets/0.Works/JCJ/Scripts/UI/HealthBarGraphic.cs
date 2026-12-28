using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>체력바 모양. 깎인 만큼 잔상이 남았다가 뒤늦게 줄어든다. 쉴드가 있으면 위에 파란 막대를 따로 그린다.</summary>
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
        [SerializeField] internal Color shieldColor = new Color(0.35f, 0.78f, 1f);
        [SerializeField] internal Color shieldTrailColor = new Color(0.75f, 0.92f, 1f);

        private Vector2 size = new Vector2(80f, 8f);
        private float ratio = 1f;
        private float trail = 1f;
        private float delay;
        private float shieldRatio;
        private float shieldTrail;
        private float shieldDelay;
        private bool showShield;

        internal void ResetTo(float value) => ResetTo(value, 0f);

        internal void ResetTo(float health, float shield)
        {
            ratio = trail = health;
            delay = 0f;
            showShield = shield > 0f;
            shieldRatio = shieldTrail = shield;
            shieldDelay = 0f;
            SetVerticesDirty();
        }

        internal void Tick(float value, Vector2 pixelSize, float deltaTime) =>
            Tick(value, 0f, pixelSize, deltaTime);

        internal void Tick(float health, float shield, Vector2 pixelSize, float deltaTime)
        {
            if (health < ratio) delay = trailDelay;
            var previousTrail = trail;
            delay -= deltaTime;
            if (delay <= 0f) trail = Mathf.MoveTowards(trail, health, trailSpeed * deltaTime);
            trail = Mathf.Max(trail, health);

            var hadShield = showShield;
            showShield = shield > 0f || shieldTrail > 0f;
            if (shield < shieldRatio) shieldDelay = trailDelay;
            var previousShieldTrail = shieldTrail;
            shieldDelay -= deltaTime;
            if (shieldDelay <= 0f) shieldTrail = Mathf.MoveTowards(shieldTrail, shield, trailSpeed * deltaTime);
            shieldTrail = Mathf.Max(shieldTrail, shield);
            if (shield <= 0f && shieldTrail <= 0f) showShield = false;

            if (Mathf.Approximately(health, ratio) && Mathf.Approximately(trail, previousTrail)
                && Mathf.Approximately(shield, shieldRatio) && Mathf.Approximately(shieldTrail, previousShieldTrail)
                && hadShield == showShield && size == pixelSize)
                return;
            ratio = health;
            shieldRatio = shield;
            size = pixelSize;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var half = size * 0.5f;
            DrawBar(vh, -half.y, half.y, trail, ratio, trailColor, color);
            if (!showShield) return;

            var gap = Mathf.Max(3f, border + 1f);
            var shieldHalf = half.y * 0.85f;
            var bottom = half.y + gap;
            DrawBar(vh, bottom, bottom + shieldHalf * 2f, shieldTrail, shieldRatio, shieldTrailColor, shieldColor);
        }

        private void DrawBar(VertexHelper vh, float bottom, float top, float trailValue, float fill,
            Color trailTint, Color fillTint)
        {
            var half = size * 0.5f;
            var mid = (bottom + top) * 0.5f;
            var barHalf = (top - bottom) * 0.5f;
            var outer = border + frame;
            if (frameColor.a > 0f) AddQuad(vh, -half.x - outer, half.x + outer, mid, barHalf + outer, frameColor);
            AddQuad(vh, -half.x - border, half.x + border, mid, barHalf + border, backgroundColor);
            AddQuad(vh, -half.x, -half.x + size.x * trailValue, mid, barHalf, trailTint);
            AddQuad(vh, -half.x, -half.x + size.x * fill, mid, barHalf, fillTint);
        }

        private void AddQuad(VertexHelper vh, float left, float right, float mid, float halfHeight, Color tint)
        {
            if (right <= left) return;
            var offset = skew * halfHeight / Mathf.Max(1f, size.y);
            var first = vh.currentVertCount;
            vh.AddVert(new Vector3(left - offset, mid - halfHeight), tint, Vector4.zero);
            vh.AddVert(new Vector3(left + offset, mid + halfHeight), tint, Vector4.zero);
            vh.AddVert(new Vector3(right + offset, mid + halfHeight), tint, Vector4.zero);
            vh.AddVert(new Vector3(right - offset, mid - halfHeight), tint, Vector4.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
