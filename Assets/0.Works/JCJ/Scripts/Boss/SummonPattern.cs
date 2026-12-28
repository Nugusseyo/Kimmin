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

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            await Telegraph(context, context.Data.TelegraphTime / speed, token);
            context.View.PlayAttack();
            await Wait(context.View.AttackLead, token);
            for (var i = 0; i < count; i++)
            {
                var offset = (i - (count - 1) * 0.5f) * spacing;
                context.Summon(minionPrefab, transform.position + transform.right * offset + transform.forward * 4f);
            }
            return true;
        }
    }
}
