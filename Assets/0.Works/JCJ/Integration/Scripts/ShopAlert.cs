using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 상점 안내의 강조. 살 수 있는 것이 있으면 느낌표가 아래의 점을 축으로 딸랑거리다 잦아들기를 되풀이하고,
    /// 웨이브 사이에는 더 자주 울리면서 안내가 통째로 커져 튄다.
    /// </summary>
    public sealed class ShopAlert : MonoBehaviour
    {
        [Tooltip("딸랑거리는 느낌표. 피벗이 흔들리는 축이다")]
        [SerializeField] private RectTransform icon;
        [SerializeField] private RectTransform key;

        [Header("딸랑거림")]
        [Tooltip("1초에 떠는 횟수")]
        [SerializeField, Min(0)] private float ringRate = 7f;
        [Tooltip("잦아드는 빠르기. 클수록 빨리 멎는다")]
        [SerializeField, Min(0)] private float ringDecay = 4.5f;

        [Header("평소")]
        [Tooltip("울리는 순간 좌우로 기우는 각도")]
        [SerializeField, Min(0)] private float ringAngle = 18f;
        [Tooltip("한 번 울리고 다시 울릴 때까지의 시간(초)")]
        [SerializeField, Min(0.1f)] private float ringInterval = 1.6f;

        [Header("웨이브 사이")]
        [SerializeField, Min(0)] private float urgentAngle = 28f;
        [Tooltip("울리는 간격(초). 안내가 튀는 박자이기도 하다")]
        [SerializeField, Min(0.1f)] private float urgentInterval = 0.7f;
        [Tooltip("안내 전체의 크기")]
        [SerializeField, Min(1)] private float urgentScale = 1.25f;
        [Tooltip("커지면서 위의 골드 표시를 가리지 않도록 내려가는 거리(1080p 기준 픽셀)")]
        [SerializeField, Min(0)] private float drop = 22f;
        [Tooltip("튈 때 더 커지는 비율")]
        [SerializeField, Min(0)] private float beatScale = 0.09f;
        [Tooltip("켜지고 꺼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float blendTime = 0.2f;

        private RectTransform area;
        private Vector2 areaPosition;
        private float sinceRing;
        private float urgency;

        internal bool IsUrgent { get; private set; }

        private void Awake()
        {
            area = (RectTransform)transform;
            areaPosition = area.anchoredPosition;
        }

        /// <param name="isAffordable">살 수 있는 것이 있는지. 없으면 강조하지 않는다</param>
        /// <param name="isResting">웨이브 사이에 쉬는 중인지</param>
        internal void Show(bool isAffordable, bool isResting)
        {
            icon.gameObject.SetActive(isAffordable);
            var isUrgent = isAffordable && isResting;
            if (isUrgent && !IsUrgent) sinceRing = 0f;
            IsUrgent = isUrgent;
        }

        private void Update()
        {
            urgency = Mathf.MoveTowards(urgency, IsUrgent ? 1f : 0f, Time.deltaTime / blendTime);
            sinceRing += Time.deltaTime;
            if (sinceRing >= (IsUrgent ? urgentInterval : ringInterval)) sinceRing = 0f;

            var angle = Mathf.Sin(sinceRing * ringRate * 2f * Mathf.PI) * Mathf.Exp(-ringDecay * sinceRing)
                * Mathf.Lerp(ringAngle, urgentAngle, urgency);
            icon.localRotation = Quaternion.Euler(0f, 0f, angle);

            var beat = Mathf.Clamp01(sinceRing / urgentInterval);
            var bump = beatScale * urgency * (1f - beat) * (1f - beat);
            area.anchoredPosition = areaPosition + Vector2.down * (drop * urgency);
            area.localScale = Vector3.one * (Mathf.Lerp(1f, urgentScale, urgency) * (1f + bump));
            key.localScale = Vector3.one * (1f + bump);
        }
    }
}
