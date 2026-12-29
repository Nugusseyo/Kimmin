using UnityEngine;

namespace JCJ
{
    public sealed class MeleeAttack : TelegraphedAttack
    {
        [Tooltip("멈춰 서는 거리보다 이만큼 더 밀려나면 헛친다")]
        [SerializeField, Min(0)] private float extraReach = 1f;
        [Tooltip("바리케이드를 때릴 때 곱하는 피해. 플레이어를 때릴 때는 곱하지 않는다")]
        [SerializeField, Min(0)] private float coverDamageScale = 1f;

        protected override void Strike()
        {
            var offset = Context.TargetPoint.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude > Context.Data.AttackRange + extraReach) return;
            var target = Context.MeleeTarget;
            var damage = target == Context.Target ? Context.Damage : Context.Damage * coverDamageScale;
            target.TakeDamage(new DamageInfo(damage, Context.TargetPoint.position, offset.normalized, attacker: Context.Attacker));
        }
    }
}
