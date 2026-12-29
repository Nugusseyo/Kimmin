using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 확성기로 방패줄을 지휘한다. 명령 중에는 줄이 멈춰 서고, 약점을 부수면 쉴드가 깨진다.
    /// 시간이 다 되면 방패줄이 한꺼번에 바리케이드를 민다.
    /// </summary>
    public sealed class IncitePattern : BossPattern
    {
        [SerializeField] internal EnemyWeakPoint[] weakPoints = Array.Empty<EnemyWeakPoint>();
        [SerializeField, Min(0.5f)] private float orderTime = 5f;
        [Tooltip("명령을 막지 못했을 때 방패줄 한 명이 미는 피해 배율")]
        [SerializeField, Min(0)] private float slamDamageScale = 0.6f;

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            var boss = GetComponent<BossController>();
            // 줄이 선 다음에 명령을 시작해야, 바로 앞에서 부른 대원도 멈춘다.
            await UniTask.Yield(PlayerLoopTiming.Update, token, true);
            if (boss) boss.HoldSummons(true);
            try
            {
                if (!await OrderAsync(context, orderTime / speed, token))
                {
                    if (boss) boss.BreakSummonShields();
                    return false;
                }

                if (boss) boss.SlamSummons(context, slamDamageScale);
                return true;
            }
            finally
            {
                if (boss) boss.HoldSummons(false);
            }
        }

        /// <returns>끝까지 명령했으면 true, 약점이 모두 부서졌으면 false</returns>
        private async UniTask<bool> OrderAsync(AttackContext context, float seconds, CancellationToken token)
        {
            foreach (var weakPoint in weakPoints)
                if (weakPoint) weakPoint.Open();
            context.View.BeginTelegraph(seconds, telegraphColor);
            Warning = warning;
            try
            {
                for (var remaining = seconds; remaining > 0f; remaining -= Time.deltaTime)
                {
                    CastRatio = remaining / seconds;
                    if (AllBroken()) return false;
                    await UniTask.Yield(PlayerLoopTiming.Update, token, true);
                }
                return !AllBroken();
            }
            finally
            {
                CastRatio = 0f;
                Warning = "";
                context.View.EndTelegraph();
                foreach (var weakPoint in weakPoints)
                    if (weakPoint) weakPoint.SetExposed(false);
            }
        }

        // 에디터에서 지운 약점이 목록에 빈 칸으로 남아도 명령이 멈추지 않게 건너뛴다.
        private bool AllBroken()
        {
            var broken = false;
            foreach (var weakPoint in weakPoints)
            {
                if (!weakPoint) continue;
                if (!weakPoint.IsBroken) return false;
                broken = true;
            }
            return broken;
        }
    }
}
