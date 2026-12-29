using System;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 게이지를 써서 들고 있는 무기의 궁극기를 쓴다. 많이 모았을수록 세다. 게이지를 끊어 쓰는 궁극기는 쓰고 남은 만큼을 남긴다.
    /// 궁극기가 없는 무기는 레이저를 쏜다. 어느 쪽이든 쓴 무기는 소모되고 다음 무기로 넘어간다.
    /// </summary>
    [RequireComponent(typeof(WeaponController), typeof(SkillGauge), typeof(LaserSkill))]
    public class UltimateSkill : MonoBehaviour
    {
        // 게이지를 여러 번 나눠 채우며 생긴 오차로 딱 맞게 모은 한 단위를 놓치지 않게 한다.
        private const float StepTolerance = 0.001f;

        [Tooltip("게이지가 이 비율보다 적으면 쓸 수 없다. 게이지를 끊어 쓰는 궁극기는 한 단위를 모아야 쓸 수 있다")]
        [SerializeField, Range(0f, 1f)] private float minGauge = 0.1f;

        private WeaponController _controller;
        private SkillGauge _gauge;
        private LaserSkill _laser;

        /// <summary>궁극기를 쓰는 순간 발생한다. 소모한 게이지의 비율(0~1)을 함께 넘긴다. 레이저를 쏠 때는 발생하지 않는다.</summary>
        public event Action<UltimateDataSO, float> Used;

        /// <summary>게이지가 들고 있는 무기의 궁극기를 쓸 만큼 모였는지.</summary>
        public bool IsCharged => GetUsableGauge(_controller.CurrentWeapon) > 0f;

        private void Awake()
        {
            _controller = GetComponent<WeaponController>();
            _gauge = GetComponent<SkillGauge>();
            _laser = GetComponent<LaserSkill>();
        }

        public void Execute()
        {
            Weapon weapon = _controller.CurrentWeapon;
            if (weapon == null || _controller.IsHolstered || _controller.IsLowered || !weapon.CanUseUltimate || !IsCharged) return;

            if (weapon.Ultimate == null)
            {
                _laser.Execute();
                weapon.Deplete();
                return;
            }

            float power = GetUsableGauge(weapon);
            _gauge.Consume(power);
            UltimateDataSO ultimate = weapon.Ultimate;
            weapon.ExecuteUltimate(power);
            Used?.Invoke(ultimate, power);
        }

        /// <summary>지금 쓰면 소모할 게이지의 비율(0~1). 쓸 수 없을 만큼 적으면 0이다.</summary>
        private float GetUsableGauge(Weapon weapon)
        {
            float ratio = _gauge.Ratio;
            float step = weapon != null && weapon.Ultimate != null ? weapon.Ultimate.GaugeStep : 0f;
            if (step > 0f) return Mathf.Floor(ratio / step + StepTolerance) * step;

            return ratio >= minGauge ? ratio : 0f;
        }
    }
}
