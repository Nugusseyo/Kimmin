using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>투사체 풀을 감싸 발사만 노출한다.</summary>
    public sealed class ProjectileLauncher : IDisposable
    {
        private readonly PrefabPool<EnemyProjectile> pool;
        private readonly Action<EnemyProjectile> release;

        public ProjectileLauncher(Transform parent, int maxPooled)
        {
            pool = new PrefabPool<EnemyProjectile>(parent, maxPooled);
            release = pool.Release;
        }

        public int ActiveCount => pool.ActiveCount;

        /// <param name="bend">날아가는 도중 바깥으로 벌어지는 정도. 0이면 직선</param>
        public void Fire(EnemyProjectile prefab, Vector3 origin, Transform targetPoint, IDamageable target,
            float speed, float damage, Vector3 bend = default)
        {
            var projectile = pool.Get(prefab, origin, Quaternion.identity);
            projectile.Launch(targetPoint, target, speed, damage, bend, release);
            EnemyEvents.RaiseProjectileFired(new ProjectileFiredInfo(projectile));
        }

        public void ReleaseAll() => pool.ReleaseAll();
        public void Dispose() => pool.Dispose();
    }
}
