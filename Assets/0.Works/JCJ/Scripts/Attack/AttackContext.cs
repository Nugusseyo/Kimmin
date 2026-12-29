using System;
using UnityEngine;

namespace JCJ
{
    public readonly struct AttackContext
    {
        public readonly EnemyData Data;
        public readonly float Damage;
        public readonly Transform TargetPoint;
        public readonly IDamageable Target;
        private readonly IDamageable cover;
        public readonly ProjectileLauncher Projectiles;
        public readonly Func<Enemy, Vector3, Enemy> Summon;
        public readonly EnemyHealth Health;
        public readonly EnemyView View;

        public AttackContext(EnemyData data, float damage, in EnemyContext context, EnemyHealth health, EnemyView view)
        {
            Data = data;
            Damage = damage;
            TargetPoint = context.TargetPoint;
            Target = context.Target;
            cover = context.Cover;
            Projectiles = context.Projectiles;
            Summon = context.Summon;
            Health = health;
            View = view;
        }

        /// <summary>근접 공격이 닿는 대상. 엄폐물이 서 있으면 엄폐물, 없거나 부서졌으면 플레이어.</summary>
        public IDamageable MeleeTarget => cover != null && cover.IsAlive ? cover : Target;
    }
}
