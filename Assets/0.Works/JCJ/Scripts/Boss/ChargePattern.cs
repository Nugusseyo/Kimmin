using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>차지하는 동안 약점을 연다. 모두 부수면 공격이 취소되고, 실패하면 큰 피해를 준다.</summary>
    public sealed class ChargePattern : BossPattern
    {
        [SerializeField] internal EnemyWeakPoint[] weakPoints = Array.Empty<EnemyWeakPoint>();
        [SerializeField, Min(0.5f)] private float chargeTime = 5f;
        [SerializeField, Min(0)] private float damageScale = 6f;

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            foreach (var weakPoint in weakPoints) weakPoint.Open();
            context.View.SetTelegraph(true);
            try
            {
                for (var remaining = chargeTime / speed; remaining > 0f; remaining -= Time.deltaTime)
                {
                    if (AllBroken()) return false;
                    await UniTask.Yield(PlayerLoopTiming.Update, token, true);
                }
                if (AllBroken()) return false;
            }
            finally
            {
                context.View.SetTelegraph(false);
                foreach (var weakPoint in weakPoints)
                    if (weakPoint) weakPoint.SetExposed(false);
            }

            context.View.PlayAttack();
            var direction = (context.TargetPoint.position - transform.position).normalized;
            context.Target.TakeDamage(
                new DamageInfo(context.Damage * damageScale, context.TargetPoint.position, direction));
            return true;
        }

        private bool AllBroken()
        {
            foreach (var weakPoint in weakPoints)
                if (!weakPoint.IsBroken) return false;
            return weakPoints.Length > 0;
        }
    }
}
