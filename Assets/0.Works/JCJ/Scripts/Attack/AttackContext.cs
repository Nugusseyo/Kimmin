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
        public readonly ProjectileLauncher Projectiles;
        public readonly Action<Enemy, Vector3> Summon;
        public readonly EnemyHealth Health;
        public readonly EnemyView View;

        public AttackContext(EnemyData data, float damage, in EnemyContext context, EnemyHealth health, EnemyView view)
        {
            Data = data;
            Damage = damage;
            TargetPoint = context.TargetPoint;
            Target = context.Target;
            Projectiles = context.Projectiles;
            Summon = context.Summon;
            Health = health;
            View = view;
        }
    }
}
