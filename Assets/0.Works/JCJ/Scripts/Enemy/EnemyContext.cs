using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>스포너가 적에게 넣어주는 외부 의존성. 적은 플레이어나 스포너 클래스를 모른다.</summary>
    public readonly struct EnemyContext
    {
        public readonly Transform TargetPoint;
        public readonly IDamageable Target;
        public readonly AttackSlots Slots;
        public readonly ProjectileLauncher Projectiles;
        public readonly Action<Enemy, Vector3> Summon;

        public EnemyContext(Transform targetPoint, IDamageable target, AttackSlots slots,
            ProjectileLauncher projectiles, Action<Enemy, Vector3> summon)
        {
            TargetPoint = targetPoint;
            Target = target;
            Slots = slots;
            Projectiles = projectiles;
            Summon = summon;
        }
    }
}
