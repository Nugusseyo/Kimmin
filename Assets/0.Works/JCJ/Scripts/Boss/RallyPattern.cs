using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 확성기로 주변 적을 북돋운다. 연설 중에는 일반 적이 빨라지고 세지며,
    /// 확성기를 부수면 강화가 풀리고 보스가 기절한다.
    /// </summary>
    public sealed class RallyPattern : BossPattern
    {
        [SerializeField] internal EnemyWeakPoint[] weakPoints = Array.Empty<EnemyWeakPoint>();
        [Tooltip("연설하는 동안 돌아가며 보여줄 말. 비우면 Warning을 그대로 쓴다")]
        [SerializeField] internal string[] lines = Array.Empty<string>();
        [SerializeField, Min(0.5f)] private float rallyTime = 5f;
        [Tooltip("연설을 막지 못했을 때 강화가 남는 시간")]
        [SerializeField, Min(0)] private float lingerTime = 4f;
        [SerializeField, Min(1)] private float damageScale = 1.5f;
        [SerializeField, Min(1)] private float speedScale = 1.3f;

        private const float LineTime = 1.4f;
        private readonly List<Enemy> rallied = new List<Enemy>();
        private string lastLine;

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            try
            {
                if (!await SpeakAsync(context, rallyTime / speed, token)) return false;
                await Wait(lingerTime / speed, token);
                return true;
            }
            finally
            {
                ClearRally();
            }
        }

        /// <returns>끝까지 연설했으면 true, 약점이 모두 부서졌으면 false</returns>
        private async UniTask<bool> SpeakAsync(AttackContext context, float seconds, CancellationToken token)
        {
            foreach (var weakPoint in weakPoints)
                if (weakPoint) weakPoint.Open();
            context.View.BeginTelegraph(seconds, telegraphColor);
            PickLine();
            RallyNearby();
            try
            {
                var spoken = 0f;
                for (var remaining = seconds; remaining > 0f; remaining -= Time.deltaTime)
                {
                    CastRatio = remaining / seconds;
                    spoken += Time.deltaTime;
                    if (spoken >= LineTime)
                    {
                        spoken = 0f;
                        PickLine();
                    }
                    RallyNearby();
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

        private void PickLine()
        {
            if (lines == null || lines.Length == 0)
            {
                Warning = warning;
                return;
            }

            var index = UnityEngine.Random.Range(0, lines.Length);
            if (lines.Length > 1 && lines[index] == lastLine) index = (index + 1) % lines.Length;
            lastLine = lines[index];
            Warning = lastLine;
        }

        private void RallyNearby()
        {
            foreach (var enemy in FindObjectsByType<Enemy>())
            {
                if (!enemy || !enemy.IsAlive || enemy.Data.IsBoss || enemy.GetComponent<BossController>()
                    || rallied.Contains(enemy)) continue;
                enemy.Rally(damageScale, speedScale);
                rallied.Add(enemy);
            }
        }

        private void ClearRally()
        {
            foreach (var enemy in rallied)
                if (enemy) enemy.ClearRally();
            rallied.Clear();
        }

        // 에디터에서 지운 약점이 목록에 빈 칸으로 남아도 연설이 멈추지 않게 건너뛴다.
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
