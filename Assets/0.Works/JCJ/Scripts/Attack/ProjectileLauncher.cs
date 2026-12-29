using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace JCJ
{
    /// <summary>투사체 풀을 감싸 발사만 노출한다.</summary>
    public sealed class ProjectileLauncher : IDisposable
    {
        private readonly PrefabPool<EnemyProjectile> pool;
        private readonly Action<EnemyProjectile> release;
        private readonly List<EnemyProjectile> buffer = new List<EnemyProjectile>();

        public ProjectileLauncher(Transform parent, int maxPooled)
        {
            pool = new PrefabPool<EnemyProjectile>(parent, maxPooled);
            release = pool.Release;
        }

        public int ActiveCount => pool.ActiveCount;
        internal Dictionary<EnemyProjectile, ObjectPool<EnemyProjectile>>.KeyCollection Active => pool.Active;

        /// <param name="bend">날아가는 도중 바깥으로 벌어지는 정도. 0이면 직선</param>
        /// <param name="attacker">쏜 적</param>
        public void Fire(EnemyProjectile prefab, Vector3 origin, Transform targetPoint, IDamageable target,
            float speed, float damage, Vector3 bend = default, Enemy attacker = null)
        {
            var projectile = pool.Get(prefab, origin, Quaternion.identity);
            projectile.Launch(targetPoint, target, speed, damage, bend, release, attacker);
            EnemyEvents.RaiseProjectileFired(new ProjectileFiredInfo(projectile));
        }

        /// <summary>날아가는 투사체를 모두 터뜨린다. 보스가 쓰러질 때 쓴다.</summary>
        internal void ShootDownAll()
        {
            buffer.AddRange(pool.Active);
            foreach (var projectile in buffer) projectile.ShootDown();
            buffer.Clear();
        }

        public void ReleaseAll() => pool.ReleaseAll();
        public void Dispose() => pool.Dispose();
    }
}
