using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>외쳐서 앞에 졸개를 부른다. 졸개에는 그때 구간의 배율이 적용된다.</summary>
    public sealed class SummonPattern : BossPattern
    {
        [SerializeField] internal Enemy minionPrefab;
        [SerializeField, Min(1)] private int count = 4;
        [SerializeField, Min(0.1f)] private float spacing = 2.5f;
        [Tooltip("보스 앞에서 플레이어 쪽으로 얼마나 앞에 세울지")]
        [SerializeField, Min(0f)] private float forward = 4f;
        [Tooltip("0보다 크면 가운데를 비우고 좌우로 나눠 세운다. 보스에게 가는 탄이 가려지지 않게 한다")]
        [SerializeField, Min(0f)] private float centerGap;
        [Tooltip("부르자마자 제자리에 세운다. 명령이 끝날 때까지 바리케이드로 붙지 않는다")]
        [SerializeField] private bool holdLine;

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            await Telegraph(context, context.Data.TelegraphTime / speed, token);
            context.View.PlayAttack();
            await Wait(context.View.AttackLead, token);
            var boss = GetComponent<BossController>();
            if (holdLine && boss) boss.HoldSummons(true);
            for (var i = 0; i < count; i++)
            {
                var position = transform.position + transform.right * Offset(i) + transform.forward * forward;
                var minion = context.Summon?.Invoke(minionPrefab, position);
                if (minion && boss) boss.NoteSummon(minion);
            }
            return true;
        }

        private float Offset(int index)
        {
            if (centerGap <= 0f) return (index - (count - 1) * 0.5f) * spacing;

            var leftCount = count / 2;
            if (index < leftCount) return -(centerGap + (leftCount - 1 - index) * spacing);
            return centerGap + (index - leftCount) * spacing;
        }
    }
}
