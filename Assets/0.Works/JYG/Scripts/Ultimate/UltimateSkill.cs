using System;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 게이지를 모두 써서 들고 있는 무기의 궁극기를 쓴다. 많이 모았을수록 세다.
    /// 궁극기가 없는 무기는 레이저를 쏜다. 어느 쪽이든 쓴 무기는 소모되고 다음 무기로 넘어간다.
    /// </summary>
    [RequireComponent(typeof(WeaponController), typeof(SkillGauge), typeof(LaserSkill))]
    public class UltimateSkill : MonoBehaviour
    {
        [Tooltip("게이지가 이 비율보다 적으면 쓸 수 없다")]
        [SerializeField, Range(0f, 1f)] private float minGauge = 0.1f;

        private WeaponController _controller;
        private SkillGauge _gauge;
        private LaserSkill _laser;

        /// <summary>궁극기를 쓰는 순간 발생한다. 소모한 게이지의 비율(0~1)을 함께 넘긴다. 레이저를 쏠 때는 발생하지 않는다.</summary>
        public event Action<UltimateDataSO, float> Used;

        /// <summary>게이지가 궁극기를 쓸 만큼 모였는지.</summary>
        public bool IsCharged => _gauge.Ratio >= minGauge;

        private void Awake()
        {
            _controller = GetComponent<WeaponController>();
            _gauge = GetComponent<SkillGauge>();
            _laser = GetComponent<LaserSkill>();
        }

        public void Execute()
        {
            Weapon weapon = _controller.CurrentWeapon;
            if (weapon == null || _controller.IsHolstered || !weapon.CanUseUltimate || !IsCharged) return;

            if (weapon.Ultimate == null)
            {
                _laser.Execute();
                weapon.Deplete();
                return;
            }

            float power = _gauge.ConsumeAll();
            UltimateDataSO ultimate = weapon.Ultimate;
            weapon.ExecuteUltimate(power);

            if (ultimate.Sound != null) AudioSource.PlayClipAtPoint(ultimate.Sound, Camera.main.transform.position);
            Used?.Invoke(ultimate, power);
        }
    }
}
