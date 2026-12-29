using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    /// <summary>
    /// 스킬 게이지를 들고 있는 무기의 궁극기 이름과 색으로 보여준다.
    /// 가득 차면 깜빡이며 누를 버튼을 알려주고, 이미 쓴 궁극기가 이어지는 무기를 들고 있으면 게이지 대신 남은 양을 보여준다.
    /// </summary>
    public class UltimateGaugeHUD : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private SkillGauge skillGauge;
        [SerializeField] private UltimateSkill ultimateSkill;
        [Tooltip("배경을 부모로 두고, 게이지 비율만큼 가로로 늘어나는 이미지")]
        [SerializeField] private Image fill;
        [SerializeField] private Text label;
        [Tooltip("궁극기가 있는 무기를 들었을 때 채우는 그림. 궁극기 색이 곱해지므로 흰색 그림을 넣는다. 비워 두면 바꾸지 않는다")]
        [SerializeField] private Sprite ultimateFill;
        [Tooltip("게이지를 끊어 쓰는 궁극기에서 한 단위마다 그어 주는 눈금. 모자라면 있는 만큼만 긋는다")]
        [SerializeField] private RectTransform[] ticks;

        [Header("카드 (비워 두면 표시하지 않는다)")]
        [Tooltip("게이지 옆의 카드. 처음 들어 있는 그림은 궁극기가 없는 무기를 들었을 때 쓴다")]
        [SerializeField] private Image card;
        [Tooltip("궁극기가 있는 무기를 들었을 때의 카드 바탕. 궁극기 색이 곱해진다")]
        [SerializeField] private Sprite ultimateCard;
        [Tooltip("카드 위에 겹치는 궁극기의 얼굴 그림")]
        [SerializeField] private Image cardFace;

        [Header("궁극기가 없는 무기")]
        [SerializeField] private string laserName = "레이저";
        [SerializeField] private Color laserColor = new(0.3f, 0.95f, 1f);

        [Header("상태")]
        [Tooltip("가득 찼을 때 이름 옆에 적는 말")]
        [SerializeField] private string readyText = "우클릭";
        [Tooltip("가득 찼을 때 1초에 깜빡이는 횟수")]
        [SerializeField, Min(0f)] private float blinkRate = 2f;
        [Tooltip("깜빡이며 가장 흐려졌을 때와, 아직 쓸 수 없을 만큼 적을 때의 투명도")]
        [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.35f;

        private Sprite _laserFill;
        private Sprite _laserCard;

        private void Awake()
        {
            _laserFill = fill.sprite;
            if (card != null) _laserCard = card.sprite;
        }

        private void LateUpdate()
        {
            Weapon weapon = weaponController.CurrentWeapon;
            if (weapon == null) return;

            if (weapon is ILastingUltimate { IsUltimateActive: true } lasting)
            {
                Show(weapon.Ultimate, lasting.UltimateRatio, lasting.UltimateLeft, 1f);
                ShowTicks(0f);
                return;
            }

            ShowTicks(weapon.Ultimate != null ? weapon.Ultimate.GaugeStep : 0f);
            float ratio = skillGauge.Ratio;
            if (ratio >= 1f)
                Show(weapon.Ultimate, ratio, readyText, Mathf.Lerp(1f, dimAlpha, Mathf.PingPong(Time.unscaledTime * blinkRate * 2f, 1f)));
            else
                Show(weapon.Ultimate, ratio, $"{Mathf.RoundToInt(ratio * 100f)}%", ultimateSkill.IsCharged ? 1f : dimAlpha);
        }

        private void Show(UltimateDataSO ultimate, float ratio, string state, float alpha)
        {
            Color color = ultimate != null ? ultimate.Color : laserColor;
            if (ultimateFill != null) fill.sprite = ultimate != null ? ultimateFill : _laserFill;
            fill.color = new Color(color.r, color.g, color.b, alpha);
            fill.rectTransform.anchorMax = new Vector2(ratio, 1f);
            label.text = $"{(ultimate != null ? ultimate.DisplayName : laserName)}  {state}";
            if (card != null) ShowCard(ultimate);
        }

        /// <param name="step">눈금 사이의 간격. 0이면 긋지 않는다</param>
        private void ShowTicks(float step)
        {
            for (int i = 0; i < ticks.Length; i++)
            {
                float position = step * (i + 1);
                // 막대의 양 끝에는 긋지 않는다.
                ticks[i].gameObject.SetActive(position > 0f && position < 0.99f);
                ticks[i].anchorMin = new Vector2(position, ticks[i].anchorMin.y);
                ticks[i].anchorMax = new Vector2(position, ticks[i].anchorMax.y);
            }
        }

        private void ShowCard(UltimateDataSO ultimate)
        {
            bool hasUltimate = ultimate != null;
            card.sprite = hasUltimate ? ultimateCard : _laserCard;
            card.color = hasUltimate ? ultimate.Color : Color.white;
            cardFace.enabled = hasUltimate;
            if (hasUltimate) cardFace.sprite = ultimate.Icon;
        }
    }
}
