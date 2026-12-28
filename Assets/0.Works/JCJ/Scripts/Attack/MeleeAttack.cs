using UnityEngine;

namespace JCJ
{
    public sealed class MeleeAttack : TelegraphedAttack
    {
        [Tooltip("멈춰 서는 거리보다 이만큼 더 밀려나면 헛친다")]
        [SerializeField, Min(0)] private float extraReach = 1f;

        protected override void Strike()
        {
            var offset = Context.TargetPoint.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude > Context.Data.AttackRange + extraReach) return;
            Context.MeleeTarget.TakeDamage(new DamageInfo(Context.Damage, Context.TargetPoint.position, offset.normalized));
        }
    }
}
