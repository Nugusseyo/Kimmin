using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>적의 콜라이더마다 붙어 JYG 무기가 준 피해를 WeaponHits로 넘긴다. 실행 중에 자동으로 붙는다.</summary>
    [DisallowMultipleComponent]
    public sealed class WeaponHitReceiver : MonoBehaviour, JYG.Weapons.IDamageable
    {
        // 맞은 적이 밀려나는 속도(m/s).
        private const float Knockback = 1f;

        private WeaponHits hits;
        private IDamageable part;

        /// <summary>맞은 적. 적의 투사체라면 null.</summary>
        internal Enemy Enemy { get; private set; }
        internal bool IsWeakPoint { get; private set; }
        internal bool IsAlive => part.IsAlive;
        internal Collider Collider { get; private set; }

        internal void Bind(WeaponHits owner, Collider hitCollider)
        {
            hits = owner;
            Collider = hitCollider;
            Enemy = GetComponentInParent<Enemy>(true);
            // 몸통, 약점, 방패, 투사체 중 이 콜라이더를 맡은 것.
            part = GetComponentInParent<IDamageable>(true);
            IsWeakPoint = part is EnemyWeakPoint;
        }

        /// <summary>JYG의 탄환과 레이저가 부른다. 여러 부위에 겹쳐 맞는 것을 거르기 위해 바로 적용하지 않는다.</summary>
        public void TakeDamage(float damage) => hits.Report(this, damage);

        internal void Touch(WeaponBullet bullet, Vector3 point) => hits.Claim(this, bullet, point);

        internal void Deliver(float damage, Vector3 point, Vector3 direction) =>
            part.TakeDamage(new DamageInfo(damage, point, direction, Knockback));
    }
}
