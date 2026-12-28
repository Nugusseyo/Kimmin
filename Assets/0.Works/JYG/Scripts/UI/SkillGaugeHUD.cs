using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    public class SkillGaugeHUD : MonoBehaviour
    {
        [SerializeField] private SkillGauge skillGauge;
        [Tooltip("배경을 부모로 두고, 게이지 비율만큼 가로로 늘어나는 이미지")]
        [SerializeField] private RectTransform fill;
        [SerializeField] private Text label;

        private void OnEnable()
        {
            skillGauge.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            skillGauge.Changed -= Refresh;
        }

        private void Refresh()
        {
            fill.anchorMax = new Vector2(skillGauge.Ratio, 1f);
            label.text = $"스킬 {Mathf.RoundToInt(skillGauge.Ratio * 100f)}%";
        }
    }
}
