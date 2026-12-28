using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    public sealed class SummonPattern : BossPattern
    {
        [SerializeField] internal Enemy minionPrefab;
        [SerializeField, Min(1)] private int count = 4;
        [SerializeField, Min(0.1f)] private float spacing = 2.5f;

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            await Telegraph(context, context.Data.TelegraphTime / speed, token);
            context.View.PlayAttack();
            for (var i = 0; i < count; i++)
            {
                var offset = (i - (count - 1) * 0.5f) * spacing;
                context.Summon(minionPrefab, transform.position + transform.right * offset + transform.forward * 2f);
            }
            return true;
        }
    }
}
