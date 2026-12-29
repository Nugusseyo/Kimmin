using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    /// <summary>조준점 둘레에 스나이퍼가 모은 힘을 고리와 숫자로 보여준다. 모으는 동안에만 보인다.</summary>
    public class ChargeGauge : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [Tooltip("모으는 동안에만 켜지는 묶음")]
        [SerializeField] private GameObject content;
        [Tooltip("모은 만큼 채워지는 고리")]
        [SerializeField] private Image ring;
        [SerializeField] private Text label;
        [Tooltip("모으는 동안 고리의 색. 왼쪽이 시작, 오른쪽이 다 모았을 때")]
        [SerializeField] private Gradient color;

        private void LateUpdate()
        {
            var sniper = weaponController.CurrentWeapon as SniperGun;
            bool isCharging = sniper != null && sniper.IsCharging;
            content.SetActive(isCharging);
            if (!isCharging) return;

            float ratio = sniper.ChargeRatio / sniper.MaxChargeRatio;
            ring.fillAmount = ratio;
            ring.color = color.Evaluate(ratio);
            label.text = $"{Mathf.RoundToInt(sniper.ChargePower * 100f)}%";
        }
    }
}
