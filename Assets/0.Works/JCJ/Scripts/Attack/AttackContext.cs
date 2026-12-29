using System;
using UnityEngine;

namespace JCJ
{
    public readonly struct AttackContext
    {
        /// <summary>공격하는 적.</summary>
        public readonly Enemy Attacker;
        public readonly EnemyData Data;
        public readonly float Damage;
        public readonly Transform TargetPoint;
        public readonly IDamageable Target;
        private readonly IDamageable cover;
        public readonly ProjectileLauncher Projectiles;
        public readonly Func<Enemy, Vector3, Enemy> Summon;
        public readonly EnemyHealth Health;
        public readonly EnemyView View;

        public AttackContext(Enemy attacker, float damage, in EnemyContext context, EnemyView view)
        {
            Attacker = attacker;
            Data = attacker.Data;
            Damage = damage;
            TargetPoint = context.TargetPoint;
            Target = context.Target;
            cover = context.Cover;
            Projectiles = context.Projectiles;
            Summon = context.Summon;
            Health = attacker.Health;
            View = view;
        }

        /// <summary>근접 공격이 닿는 대상. 엄폐물이 서 있으면 엄폐물, 없거나 부서졌으면 플레이어.</summary>
        public IDamageable MeleeTarget => cover != null && cover.IsAlive ? cover : Target;
    }
}
