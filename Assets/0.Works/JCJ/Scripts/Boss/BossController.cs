using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>등록된 패턴을 순서대로 반복하고, 저지당하면 기절한다. 체력이 줄면 분노해 빨라진다.</summary>
    public sealed class BossController : EnemyAttack
    {
        [SerializeField] internal BossPattern[] patterns = Array.Empty<BossPattern>();
        [SerializeField, Min(0.1f)] private float restTime = 1.5f;
        [SerializeField, Min(0.1f)] private float stunTime = 3f;
        [SerializeField, Range(0, 1)] private float enrageHealthRatio = 0.5f;
        [SerializeField, Min(1)] private float enrageSpeed = 1.5f;

        private AttackContext context;
        private CancellationTokenSource cancellation;

        public bool IsEnraged { get; private set; }
        public bool IsStunned { get; private set; }
        /// <summary>실행 중인 패턴. 쉬거나 기절한 동안은 null.</summary>
        public BossPattern CurrentPattern { get; private set; }
        /// <summary>큰 공격이 끝날 때까지 남은 비율. 모으는 중이 아니면 0.</summary>
        public float CastRatio => CurrentPattern ? CurrentPattern.CastRatio : 0f;

        public override void Begin(in AttackContext attackContext)
        {
            Cancel();
            context = attackContext;
            IsEnraged = false;
            // 빈 목록으로 돌리면 기다리는 곳 없이 무한 반복한다.
            if (!Array.Exists(patterns, pattern => pattern)) return;
            cancellation = new CancellationTokenSource();
            RunAsync(cancellation.Token).Forget();
        }

        public override void Tick(float deltaTime)
        {
            if (IsEnraged || context.Health.Ratio > enrageHealthRatio) return;
            IsEnraged = true;
            context.View.SetEnraged(true);
            EnemyEvents.RaiseBossMoment(new BossMomentInfo(BossMoment.Enraged, transform.position, context.Data));
            EnemyEvents.RaiseGroundShaken(new GroundShakeInfo(GroundShakeKind.Impact, transform.position, 0.7f));
        }

        public override void Cancel()
        {
            var source = cancellation;
            if (source == null) return;
            cancellation = null;
            source.Cancel();
            source.Dispose();
            CurrentPattern = null;
        }

        private async UniTaskVoid RunAsync(CancellationToken token)
        {
            for (var i = 0; !token.IsCancellationRequested; i = (i + 1) % patterns.Length)
            {
                if (!patterns[i]) continue;
                CurrentPattern = patterns[i];
                var completed = await patterns[i].ExecuteAsync(context, Speed, token);
                CurrentPattern = null;
                if (!completed) await StunAsync(token);
                await BossPattern.Wait(restTime / Speed, token);
            }
        }

        private float Speed => IsEnraged ? enrageSpeed : 1f;

        private async UniTask StunAsync(CancellationToken token)
        {
            IsStunned = true;
            context.View.SetStunned(true);
            try
            {
                await BossPattern.Wait(stunTime, token);
            }
            finally
            {
                IsStunned = false;
                context.View.SetStunned(false);
            }
        }
    }
}
