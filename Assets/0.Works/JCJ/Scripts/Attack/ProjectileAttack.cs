using UnityEngine;

namespace JCJ
{
    public sealed class ProjectileAttack : TelegraphedAttack
    {
        [SerializeField] internal EnemyProjectile projectilePrefab;
        [SerializeField] internal Transform muzzle;
        [SerializeField, Min(0.1f)] internal float projectileSpeed = 9f;
        [Tooltip("날아오는 도중 위로 솟는 높이. 앞에 선 근접 적의 몸에 가려지지 않게 한다")]
        [SerializeField, Min(0)] private float arcHeight = 1.5f;

        protected override void Strike()
        {
            var origin = muzzle ? muzzle.position : transform.position;
            Context.Projectiles.Fire(projectilePrefab, origin, Context.TargetPoint, Context.Target,
                projectileSpeed, Context.Damage, Vector3.up * arcHeight, Context.Attacker);
        }
    }
}
