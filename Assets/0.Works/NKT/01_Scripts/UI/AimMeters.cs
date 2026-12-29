using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>
    /// 조준점 둘레의 표시. 벌 스나이퍼의 조준경과 차징, 스컹크의 가스 막대.
    /// 조준하는 동안 시간이 느려져도 조준경은 제 빠르기로 움직인다(SetUpdate).
    /// </summary>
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

        // 100%를 넘기면 1, 더 모을 수 없으면 2
        private int chargeStage;
        private bool low;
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

        /// <summary>매 프레임 불러도 된다. 100%가 되는 순간과 더 모을 수 없게 된 순간에 번쩍인다.</summary>
        /// <param name="ratio">모은 정도. 1이면 100%, 0이면 조준경을 치운다</param>
        /// <param name="max">더 모을 수 없는 정도</param>
        public void SetCharge(float ratio, float max = 1f)
        {
            bool charging = ratio > 0f;
            crosshair.enabled = !charging;
            if (scope.gameObject.activeSelf != charging) ShowScope(charging);
            if (!charging) return;

            bool crowded = transform.position.y < chargeRoom * canvas.scaleFactor;
            charge.anchoredPosition = new Vector2(0f, crowded ? -chargeY : chargeY);

            int maxPercent = Mathf.RoundToInt(max * 100f);
            int percent = Mathf.Min(maxPercent, Mathf.FloorToInt(ratio * 100f + 0.001f));
            if (percent == shownPercent) return;
            shownPercent = percent;
            chargeText.SetText("{0}%", percent);
            for (int i = 0; i < chargeArrows.Length; i++)
                chargeArrows[i].color = ArrowColor(percent, maxPercent, (float)i / chargeArrows.Length);

            int stage = percent >= maxPercent ? 2 : percent >= 100 ? 1 : 0;
            if (stage > chargeStage) Flash(stage);
            else if (stage < chargeStage) SetChargeStage(stage);
        }

        // 100%까지 아래부터 켜지고, 100%를 넘기면 다시 아래부터 다 모은 색으로 바뀐다.
        private Color ArrowColor(int percent, int maxPercent, float along)
        {
            if (percent >= maxPercent || percent > Mathf.Lerp(100f, maxPercent, along)) return chargeDone;
            return percent > 100f * along ? chargeOn : chargeOff;
        }

        private void ShowScope(bool visible)
        {
            scope.DOKill();
            scope.gameObject.SetActive(visible);
            shownPercent = -1;
            SetChargeStage(0);
            if (visible) scope.DOScale(1f, 0.12f).From(0.8f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        private void SetChargeStage(int stage)
        {
            chargeStage = stage;
            scopeRing.color = chargeText.color = stage == 0 ? Color.white : stage == 1 ? chargeOn : chargeDone;
            scopeRing.rectTransform.DOKill(true);
            chargeText.rectTransform.DOKill(true);
            scopeBurst.rectTransform.DOKill();
            scopeBurst.DOKill();
            scopeBurst.enabled = stage > 0;
        }

        private void Flash(int stage)
        {
            SetChargeStage(stage);
            scopeRing.rectTransform.DOPunchScale(Vector3.one * 0.08f, 0.25f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
            chargeText.rectTransform.DOPunchScale(Vector3.one * 0.3f, 0.25f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
            scopeBurst.rectTransform.DOScale(1.1f, 0.35f).From(0.85f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            scopeBurst.DOFade(0f, 0.2f).From(1f).SetDelay(0.15f).SetUpdate(true).SetLink(gameObject);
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
