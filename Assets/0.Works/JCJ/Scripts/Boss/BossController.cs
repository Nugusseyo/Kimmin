using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>등록된 패턴을 순서대로 반복하고, 저지당하면 기절한다.</summary>
    public sealed class BossController : EnemyAttack
    {
        [SerializeField] internal BossPattern[] patterns = Array.Empty<BossPattern>();
        [SerializeField, Min(0.1f)] private float restTime = 1.5f;
        [SerializeField, Min(0.1f)] private float stunTime = 3f;
        [SerializeField, Range(0, 1)] private float enrageHealthRatio = 0.5f;
        [SerializeField, Min(1)] private float enrageSpeed = 1.5f;

        private CancellationTokenSource cancellation;

        public string CurrentPattern { get; private set; } = "";

        public override void Begin(in AttackContext context)
        {
            Cancel();
            if (patterns.Length == 0) return;
            cancellation = new CancellationTokenSource();
            RunAsync(context, cancellation.Token).Forget();
        }

        public override void Tick(float deltaTime) { }

        public override void Cancel()
        {
            var source = cancellation;
            if (source == null) return;
            cancellation = null;
            source.Cancel();
            source.Dispose();
            CurrentPattern = "";
        }

        private async UniTaskVoid RunAsync(AttackContext context, CancellationToken token)
        {
            for (var i = 0; !token.IsCancellationRequested; i = (i + 1) % patterns.Length)
            {
                var speed = context.Health.Ratio <= enrageHealthRatio ? enrageSpeed : 1f;
                CurrentPattern = patterns[i].GetType().Name;
                var completed = await patterns[i].ExecuteAsync(context, speed, token);
                if (!completed) await StunAsync(context, token);
                CurrentPattern = "Rest";
                await BossPattern.Wait(restTime / speed, token);
            }
        }

        private async UniTask StunAsync(AttackContext context, CancellationToken token)
        {
            CurrentPattern = "Stunned";
            context.View.SetStunned(true);
            try
            {
                await BossPattern.Wait(stunTime, token);
            }
            finally
            {
                context.View.SetStunned(false);
            }
        }
    }
}
