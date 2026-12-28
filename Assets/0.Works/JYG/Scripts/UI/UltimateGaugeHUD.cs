using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    /// <summary>
    /// 스킬 게이지를 들고 있는 무기의 궁극기 이름과 색으로 보여준다.
    /// 가득 차면 깜빡이며 누를 버튼을 알려주고, 폭주하는 스컹크를 들고 있으면 게이지 대신 남은 시간을 보여준다.
    /// </summary>
    public class UltimateGaugeHUD : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private SkillGauge skillGauge;
        [SerializeField] private UltimateSkill ultimateSkill;
        [Tooltip("배경을 부모로 두고, 게이지 비율만큼 가로로 늘어나는 이미지")]
        [SerializeField] private Image fill;
        [SerializeField] private Text label;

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

        private void LateUpdate()
        {
            Weapon weapon = weaponController.CurrentWeapon;
            if (weapon == null) return;

            if (weapon is Flamethrower { IsRampaging: true } skunk)
            {
                Show(weapon.Ultimate, skunk.RampageRatio, $"{skunk.RampageTime:0.0}초", 1f);
                return;
            }

            float ratio = skillGauge.Ratio;
            if (ratio >= 1f)
                Show(weapon.Ultimate, ratio, readyText, Mathf.Lerp(1f, dimAlpha, Mathf.PingPong(Time.unscaledTime * blinkRate * 2f, 1f)));
            else
                Show(weapon.Ultimate, ratio, $"{Mathf.RoundToInt(ratio * 100f)}%", ultimateSkill.IsCharged ? 1f : dimAlpha);
        }

        private void Show(UltimateDataSO ultimate, float ratio, string state, float alpha)
        {
            Color color = ultimate != null ? ultimate.Color : laserColor;
            fill.color = new Color(color.r, color.g, color.b, alpha);
            fill.rectTransform.anchorMax = new Vector2(ratio, 1f);
            label.text = $"{(ultimate != null ? ultimate.DisplayName : laserName)}  {state}";
        }
    }
}
