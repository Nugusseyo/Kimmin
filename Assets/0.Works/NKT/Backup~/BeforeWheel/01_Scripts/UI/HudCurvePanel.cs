using UnityEngine;

namespace Kimmin.UI
{
    /// <summary>
    /// 헬멧 안쪽에 비친 것처럼 패널을 휘게 하는 설정값. 안에 있는 그림과 글자에는 <see cref="HudCurve"/>를 붙인다.
    /// 메시를 직접 휘기 때문에 카메라 설정과 상관없이 Overlay 캔버스에서도 동작한다.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class HudCurvePanel : MonoBehaviour
    {
        [SerializeField, Tooltip("화면 바깥쪽이 오른쪽이면 켠다")] private bool outerIsRight;
        [SerializeField] private float outerScale = 1.06f;
        [SerializeField] private float innerScale = 0.82f;
        [SerializeField, Tooltip("안쪽으로 갈수록 폭이 줄어드는 정도")] private float squeeze = 0.08f;
        [SerializeField, Tooltip("가운데가 처지는 정도(px)")] private float sag = 16f;
        [SerializeField, Tooltip("안쪽 끝이 올라가는 정도(px)")] private float rise = 26f;

        private RectTransform rect;

        public Vector2 Size => ((RectTransform)transform).rect.size;

        private void OnEnable() => RebindChildren();
        private void OnDisable() => RebindChildren();

        private void RebindChildren()
        {
            foreach (HudCurve curve in GetComponentsInChildren<HudCurve>(true)) curve.Rebind();
        }

        /// <summary>패널 로컬 좌표를 휜 위치로 옮긴다.</summary>
        public Vector3 Bend(Vector3 p)
        {
            if (rect == null) rect = (RectTransform)transform;
            Rect r = rect.rect;
            if (r.width <= 0f) return p;

            float t = (p.x - r.xMin) / r.width;
            if (outerIsRight) t = 1f - t;

            float scale = Mathf.LerpUnclamped(outerScale, innerScale, t);
            float x = t * (1f - squeeze * t);
            if (outerIsRight) x = 1f - x;

            p.x = r.xMin + x * r.width;
            p.y = r.center.y + (p.y - r.center.y) * scale + rise * t - sag * 4f * t * (1f - t);
            return p;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            foreach (HudCurve curve in GetComponentsInChildren<HudCurve>(true)) curve.Refresh();
        }
#endif
    }
}
