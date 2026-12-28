using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 등록된 패턴을 순서대로 반복하고, 저지당하면 기절한다.
    /// 체력이 줄면 분노해 빨라지고 분노 패턴이 순서에 더해진다.
    /// </summary>
    public sealed class BossController : EnemyAttack
    {
        [SerializeField] internal BossPattern[] patterns = Array.Empty<BossPattern>();
        [Tooltip("분노한 뒤에만 쓰는 패턴. 분노하면 바로 다음 차례에 나온다")]
        [SerializeField] internal BossPattern[] enragedPatterns = Array.Empty<BossPattern>();
        [SerializeField, Min(0.1f)] private float restTime = 1.5f;
        [SerializeField, Min(0.1f)] private float stunTime = 3f;
        [SerializeField, Range(0, 1)] private float enrageHealthRatio = 0.5f;
        [SerializeField, Min(1)] private float enrageSpeed = 1.5f;

        private AttackContext context;
        private CancellationTokenSource cancellation;
        private int next;

        public bool IsEnraged { get; private set; }
        public bool IsStunned { get; private set; }
        /// <summary>실행 중인 패턴. 쉬거나 기절한 동안은 null.</summary>
        public BossPattern CurrentPattern { get; private set; }
        /// <summary>큰 공격이 끝날 때까지 남은 비율. 모으는 중이 아니면 0.</summary>
        public float CastRatio => CurrentPattern ? CurrentPattern.CastRatio : 0f;
        /// <summary>곧 나올 공격을 알리는 문구. 예고하는 중이 아니면 빈 문자열.</summary>
        public string Warning => CurrentPattern ? CurrentPattern.Warning : "";

        public override void Begin(in AttackContext attackContext)
        {
            Cancel();
            context = attackContext;
            // 빈 목록으로 돌리면 기다리는 곳 없이 무한 반복한다.
            if (!Array.Exists(patterns, pattern => pattern)) return;
            next = 0;
            cancellation = new CancellationTokenSource();
            RunAsync(cancellation.Token).Forget();
        }

        public override void Tick(float deltaTime)
        {
            // 기절한 동안 분노하면 파란 몸과 '기절했다' 문구에 분노 신호가 겹치므로 깨어난 뒤로 미룬다.
            if (IsEnraged || IsStunned || context.Health.Ratio > enrageHealthRatio) return;
            IsEnraged = true;
            next = patterns.Length;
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
            // 이미 쏜 공격이 보스를 쓰러뜨린 뒤에 날아와 맞지 않게 한다.
            if (!context.Health.IsAlive) context.Projectiles.ShootDownAll();
        }

        // 풀에서 다시 나온 보스가 걸어오는 동안 분노한 모습으로 보이지 않게 한다.
        private void OnDisable() => IsEnraged = false;

        private async UniTaskVoid RunAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                CurrentPattern = NextPattern();
                var completed = await CurrentPattern.ExecuteAsync(context, Speed, token);
                CurrentPattern = null;
                if (!completed) await StunAsync(token);
                await BossPattern.Wait(restTime / Speed, token);
            }
        }

        private BossPattern NextPattern()
        {
            while (true)
            {
                var index = next % (patterns.Length + (IsEnraged ? enragedPatterns.Length : 0));
                next = index + 1;
                var pattern = index < patterns.Length ? patterns[index] : enragedPatterns[index - patterns.Length];
                if (pattern) return pattern;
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
