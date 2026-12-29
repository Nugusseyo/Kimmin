using JYG.Items;
using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>강한 공격에 화면을 흔든다. 세기는 무기, 궁극기, 폭탄의 자료에 있는 Shake가 정하고 0이면 흔들지 않는다.</summary>
    public sealed class SkillShake : MonoBehaviour
    {
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private WeaponController weapons;
        [SerializeField] private UltimateSkill ultimate;

        private void OnEnable()
        {
            weapons.WeaponHit += OnWeaponHit;
            ultimate.Used += OnUltimateUsed;
            GoldenBomb.Exploded += OnBombExploded;
        }

        private void OnDisable()
        {
            weapons.WeaponHit -= OnWeaponHit;
            ultimate.Used -= OnUltimateUsed;
            GoldenBomb.Exploded -= OnBombExploded;
        }

        private void OnWeaponHit(Weapon weapon) => cameraShake.Shake(weapon.Data.Shake);

        private void OnUltimateUsed(UltimateDataSO data, float power) => cameraShake.Shake(data.Shake);

        private void OnBombExploded(GoldenBombDataSO data) => cameraShake.Shake(data.Shake);
    }
}
