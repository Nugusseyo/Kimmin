using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>조준점 둘레의 표시. 벌 스나이퍼의 조준경과 차징, 스컹크의 가스 막대.</summary>
    public class AimMeters : MonoBehaviour
    {
        [Header("차징 (벌 스나이퍼)")]
        [SerializeField, Tooltip("평소의 하얀 조준점. 모으는 동안에는 조준경이 대신한다")] private Image crosshair;
        [SerializeField, Tooltip("조준경 전체. 모으는 동안에만 켠다")] private RectTransform scope;
        [SerializeField] private Image scopeRing;
        [SerializeField, Tooltip("다 모인 순간 퍼지는 빛살")] private Image scopeBurst;
        [SerializeField, Tooltip("화살표와 퍼센트")] private RectTransform charge;
        [SerializeField, Tooltip("아래부터 차례로 켜진다")] private Image[] chargeArrows;
        [SerializeField] private TMP_Text chargeText;
        [SerializeField] private Color chargeOff = Color.gray;
        [SerializeField] private Color chargeOn = Color.yellow;
        [SerializeField] private Color chargeDone = Color.red;
        [SerializeField, Min(0f), Tooltip("조준점이 화면 아래에서 이만큼 안에 있으면 화살표를 조준경 위로 옮긴다")] private float chargeRoom = 345f;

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
        private int shownPercent = -1;
        private float chargeY;
        private Canvas canvas;

        private void Awake()
        {
            canvas = crosshair.canvas.rootCanvas;
            chargeY = charge.anchoredPosition.y;
            scope.gameObject.SetActive(false);
            HideGauge();
        }

        /// <summary>매 프레임 불러도 된다. 0이면 조준경을 치운다.</summary>
        public void SetCharge(float ratio)
        {
            bool charging = ratio > 0f;
            crosshair.enabled = !charging;
            if (scope.gameObject.activeSelf != charging) ShowScope(charging);
            if (!charging) return;

            bool crowded = transform.position.y < chargeRoom * canvas.scaleFactor;
            charge.anchoredPosition = new Vector2(0f, crowded ? -chargeY : chargeY);

            int percent = Mathf.FloorToInt(Mathf.Min(ratio, 1f) * 100f + 0.001f);
            if (percent == shownPercent) return;
            shownPercent = percent;
            chargeText.SetText("{0}%", percent);
            bool nowFull = percent >= 100;
            for (int i = 0; i < chargeArrows.Length; i++)
                chargeArrows[i].color = nowFull ? chargeDone : percent > 100 * i / chargeArrows.Length ? chargeOn : chargeOff;
            if (nowFull && !full) Flash();
            else if (!nowFull && full) SetFull(false);
        }

        private void ShowScope(bool visible)
        {
            scope.DOKill();
            scope.gameObject.SetActive(visible);
            shownPercent = -1;
            SetFull(false);
            if (visible) scope.DOScale(1f, 0.12f).From(0.8f).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        private void SetFull(bool value)
        {
            full = value;
            scopeRing.color = value ? chargeOn : Color.white;
            chargeText.color = value ? chargeOn : Color.white;
            scopeRing.rectTransform.DOKill(true);
            chargeText.rectTransform.DOKill(true);
            scopeBurst.rectTransform.DOKill();
            scopeBurst.DOKill();
            scopeBurst.enabled = value;
        }

        private void Flash()
        {
            SetFull(true);
            scopeRing.rectTransform.DOPunchScale(Vector3.one * 0.08f, 0.25f, 6, 0.6f).SetLink(gameObject);
            chargeText.rectTransform.DOPunchScale(Vector3.one * 0.3f, 0.25f, 6, 0.6f).SetLink(gameObject);
            scopeBurst.rectTransform.DOScale(1.1f, 0.35f).From(0.85f).SetEase(Ease.OutCubic).SetLink(gameObject);
            scopeBurst.DOFade(0f, 0.2f).From(1f).SetDelay(0.15f).SetLink(gameObject);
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
