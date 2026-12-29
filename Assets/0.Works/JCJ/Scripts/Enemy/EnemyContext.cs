using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>스포너가 적에게 넣어주는 외부 의존성. 적은 플레이어나 스포너 클래스를 모른다.</summary>
    public readonly struct EnemyContext
    {
        public readonly Transform TargetPoint;
        public readonly IDamageable Target;
        public readonly IDamageable Cover;
        public readonly AttackSlots Slots;
        public readonly EnemyCrowd Crowd;
        public readonly ProjectileLauncher Projectiles;
        public readonly Func<Enemy, Vector3, Enemy> Summon;

        public EnemyContext(Transform targetPoint, IDamageable target, AttackSlots slots, EnemyCrowd crowd,
            ProjectileLauncher projectiles, Func<Enemy, Vector3, Enemy> summon, IDamageable cover = null)
        {
            TargetPoint = targetPoint;
            Target = target;
            Cover = cover;
            Slots = slots;
            Crowd = crowd;
            Projectiles = projectiles;
            Summon = summon;
        }

        /// <summary>공격할 플레이어가 살아 있는지. 쓰러졌거나 오브젝트가 파괴됐으면 false.</summary>
        public bool HasTarget => TargetPoint && Target != null && Target.IsAlive;
    }
}
