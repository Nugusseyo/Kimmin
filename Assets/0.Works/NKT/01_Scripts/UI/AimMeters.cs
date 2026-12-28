using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>조준점 둘레의 차징 테두리와 가스 막대.</summary>
    public class AimMeters : MonoBehaviour
    {
        [Header("차징 (벌 스나이퍼)")]
        [SerializeField, Tooltip("평소의 하얀 조준점. 모으는 동안에는 테두리가 대신한다")] private Image crosshair;
        [SerializeField] private Image chargeTrack;
        [SerializeField] private Image chargeFill;
        [SerializeField] private Image chargeFull;
        [SerializeField, Tooltip("다 모인 순간 퍼지는 빛살")] private Image chargeBurst;

        [Header("가스 (스컹크)")]
        [SerializeField, Tooltip("막대 전체. 끄고 켠다")] private RectTransform gauge;
        [SerializeField] private Image gaugeTrack;
        [SerializeField] private Image gaugeFill;
        [SerializeField, Tooltip("조준점 가운데를 축으로 도는 눈금")] private RectTransform gaugeMark;
        [SerializeField, Tooltip("막대가 차지하는 각도. 그림과 맞춘다")] private float gaugeArc = 87.2f;
        [SerializeField] private Color gaugeNormal = Color.green;
        [SerializeField] private Color gaugeLow = Color.red;
        [SerializeField, Tooltip("거의 없을 때 빈 막대에 입히는 색")] private Color gaugeTrackLow = new(1f, 0.42f, 0.46f);
        [SerializeField, Range(0f, 1f)] private float gaugeLowRatio = 0.2f;

        private bool full, low;

        private void Awake()
        {
            chargeBurst.enabled = false;
            SetCharge(0f);
            HideGauge();
        }

        /// <summary>매 프레임 불러도 된다. 0이면 숨긴다.</summary>
        public void SetCharge(float ratio)
        {
            bool nowFull = ratio >= 1f;
            bool charging = ratio > 0f && !nowFull;
            crosshair.enabled = ratio <= 0f;
            chargeTrack.enabled = charging;
            chargeFill.enabled = charging;
            chargeFull.enabled = nowFull;
            if (charging) chargeFill.fillAmount = ratio;
            if (nowFull == full) return;

            full = nowFull;
            chargeFull.rectTransform.DOKill(true);
            chargeBurst.rectTransform.DOKill();
            chargeBurst.DOKill();
            chargeBurst.enabled = full;
            if (!full) return;
            chargeFull.rectTransform.DOPunchScale(Vector3.one * 0.25f, 0.25f, 6, 0.6f).SetLink(gameObject);
            chargeBurst.rectTransform.DOScale(1.25f, 0.35f).From(0.75f).SetEase(Ease.OutCubic).SetLink(gameObject);
            chargeBurst.DOFade(0f, 0.2f).From(1f).SetDelay(0.15f).SetLink(gameObject);
        }

        /// <summary>매 프레임 불러도 된다.</summary>
        /// <param name="ratio">남은 정도(0~1)</param>
        /// <param name="minRatio">다시 뿌리는 데 필요한 정도(0~1). 0이면 눈금을 숨긴다</param>
        public void SetGauge(float ratio, float minRatio)
        {
            if (!gauge.gameObject.activeSelf)
            {
                gauge.gameObject.SetActive(true);
                low = false;
            }
            gaugeFill.fillAmount = Mathf.Clamp01(ratio) * gaugeArc / 360f;
            gaugeMark.gameObject.SetActive(minRatio > 0f);
            gaugeMark.localRotation = Quaternion.Euler(0f, 0f, gaugeArc * Mathf.Clamp01(minRatio));

            bool nowLow = ratio <= Mathf.Max(gaugeLowRatio, minRatio);
            gaugeFill.color = nowLow ? gaugeLow : gaugeNormal;
            gaugeTrack.color = nowLow ? gaugeTrackLow : Color.white;
            if (nowLow && !low)
            {
                gauge.DOKill(true);
                gauge.DOPunchScale(Vector3.one * 0.12f, 0.25f, 8, 0.6f).SetLink(gameObject);
            }
            low = nowLow;
        }

        public void HideGauge() => gauge.gameObject.SetActive(false);
    }
}
