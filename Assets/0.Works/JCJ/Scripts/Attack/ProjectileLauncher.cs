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

        public void Fire(EnemyProjectile prefab, Vector3 origin, Transform targetPoint, IDamageable target,
            float speed, float damage)
        {
            var projectile = pool.Get(prefab, origin, Quaternion.identity);
            projectile.Launch(targetPoint, target, speed, damage, release);
        }

        public void ReleaseAll() => pool.ReleaseAll();
        public void Dispose() => pool.Dispose();
    }
}
