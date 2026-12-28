using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>
    /// WeakPointHud의 조준 위치(기본은 마우스 커서)에 그리는 조준점.
    /// 켜져 있는 동안 기본 커서를 숨긴다. 상점처럼 커서가 필요한 화면에서는 이 오브젝트를 끈다.
    /// </summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CrosshairGraphic : MaskableGraphic
    {
        private const float ReferenceHeight = 1080f;

        [SerializeField] private bool hideSystemCursor = true;
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(0)] private float dotRadius = 4f;
        [SerializeField, Min(0)] private float gap = 14f;
        [SerializeField, Min(1)] private float length = 13f;
        [SerializeField, Min(0.5f)] private float width = 3.5f;
        [SerializeField, Min(0)] private float outlineWidth = 2.75f;
        [SerializeField] private Color outlineColor = new Color(0f, 0f, 0f, 0.9f);

        private WeakPointHud hud;
        private float lineScale = 1f;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying) return;
            hud = GetComponentInParent<WeakPointHud>();
            if (hideSystemCursor) Cursor.visible = false;
        }

        protected override void OnDisable()
        {
            if (Application.isPlaying && hideSystemCursor) Cursor.visible = true;
            base.OnDisable();
        }

        private void LateUpdate()
        {
            if (!hud || !hud.ViewCamera) return;
            transform.position = hud.AimPoint;

            var resolution = hud.ViewCamera.pixelHeight / ReferenceHeight;
            if (Mathf.Approximately(resolution, lineScale)) return;
            lineScale = resolution;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Draw(vh, outlineColor, outlineWidth * lineScale);
            Draw(vh, color, 0f);
        }

        private void Draw(VertexHelper vh, Color tint, float expand)
        {
            var start = gap * lineScale - expand;
            var end = (gap + length) * lineScale + expand;
            for (var i = 0; i < 4; i++)
            {
                var direction = UiShape.Direction(i * 90f);
                UiShape.AddLine(vh, direction * start, direction * end, width * lineScale * 0.5f + expand, tint);
            }
            UiShape.AddDiamond(vh, dotRadius * lineScale + expand, tint);
        }
    }
}
