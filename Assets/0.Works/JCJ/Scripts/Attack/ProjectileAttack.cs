using UnityEngine;

namespace JCJ
{
    public sealed class ProjectileAttack : TelegraphedAttack
    {
        [SerializeField] internal EnemyProjectile projectilePrefab;
        [SerializeField] internal Transform muzzle;
        [SerializeField, Min(0.1f)] internal float projectileSpeed = 9f;

        protected override void Strike()
        {
            var origin = muzzle ? muzzle.position : transform.position;
            Context.Projectiles.Fire(projectilePrefab, origin, Context.TargetPoint, Context.Target,
                projectileSpeed, Context.Damage);
        }
    }
}
