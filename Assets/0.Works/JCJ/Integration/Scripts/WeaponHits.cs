using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 플레이어에 붙인다. 피해와 스킬 게이지는 JYG의 탄환과 Player가 맡고, 여기서는 명중할 때마다 상점에서 산 능력을 더한다.
    /// 탄환은 피해를 준 직후에 WeaponHit을 알리므로 바로 앞에 온 피격 이벤트가 그 탄환이 맞힌 곳이다.
    /// </summary>
    [RequireComponent(typeof(WeaponController), typeof(SkillGauge))]
    public sealed class WeaponHits : MonoBehaviour
    {
        [SerializeField] private WeaponUpgrades upgrades;
        [SerializeField] private ShotEffects shotEffects;

        private WeaponController weapons;
        private SkillGauge gauge;
        private Enemy hitEnemy;
        private EnemyWeakPoint hitWeakPoint;
        private Vector3 hitPoint;

        private void Awake()
        {
            weapons = GetComponent<WeaponController>();
            gauge = GetComponent<SkillGauge>();
        }

        private void OnEnable()
        {
            EnemyEvents.BodyHit += OnBodyHit;
            EnemyEvents.WeakPointHit += OnWeakPointHit;
            weapons.WeaponHit += OnWeaponHit;
        }

        private void OnDisable()
        {
            EnemyEvents.BodyHit -= OnBodyHit;
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
            weapons.WeaponHit -= OnWeaponHit;
            Forget();
        }

        // 레이저나 쪼기처럼 탄환이 아닌 피해가 다음 탄환의 명중으로 오해되지 않게 한다.
        private void LateUpdate() => Forget();

        private void OnBodyHit(BodyHitInfo info) => Remember(info.Enemy, null, info.Position);

        private void OnWeakPointHit(WeakPointHitInfo info) =>
            Remember(info.Enemy, info.WeakPoint, info.Position);

        private void Remember(Enemy enemy, EnemyWeakPoint weakPoint, Vector3 point)
        {
            hitEnemy = enemy;
            hitWeakPoint = weakPoint;
            hitPoint = point;
        }

        private void Forget() => Remember(null, null, default);

        private void OnWeaponHit(Weapon weapon)
        {
            // 적의 투사체를 맞혔을 때는 맞은 적이 없다.
            if (!hitEnemy) return;

            var enemy = hitEnemy;
            var weakPoint = hitWeakPoint;
            var point = hitPoint;
            var traits = upgrades.TraitsOf(upgrades.NumberOf(weapon));
            var direction = (point - weapon.transform.position).normalized;
            if (weakPoint && weakPoint.IsAlive && traits.WeakPointBonus > 0f)
                weakPoint.TakeDamage(new DamageInfo(weapon.HitDamage * traits.WeakPointBonus, point, direction, shield: weapon.ShieldRule));
            if (traits.Slow > 0f) enemy.Slow(traits.Slow, traits.SlowDuration);
            // 직접 맞은 적의 게이지는 Player가 이미 채웠다. 폭발에 휘말린 적도 하나마다 똑같이 채운다.
            gauge.Add(weapon.GaugePerHit * shotEffects.Apply(traits, weapon, enemy, point, direction));
            Forget();
        }
    }
}
