using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 등록된 패턴을 순서대로 반복하고, 저지당하면 기절한다.
    /// 체력이 줄면 분노해 1페이즈를 멈추고, 분노 패턴만 반복한다.
    /// </summary>
    public sealed class BossController : EnemyAttack
    {
        [SerializeField] internal BossPattern[] patterns = Array.Empty<BossPattern>();
        [Tooltip("분노하면 이 목록만 순서대로 반복한다. 1페이즈 패턴은 멈춘다")]
        [SerializeField] internal BossPattern[] enragedPatterns = Array.Empty<BossPattern>();
        [SerializeField, Min(0.1f)] private float restTime = 1.5f;
        [SerializeField, Min(0.1f)] private float stunTime = 3f;
        [Tooltip("그로기에 빠지는 순간 화면이 흔들리는 세기")]
        [SerializeField, Range(0, 1)] private float stunShake = 0.8f;
        [SerializeField, Range(0, 1)] private float enrageHealthRatio = 0.5f;
        [SerializeField, Min(1)] private float enrageSpeed = 1.5f;

        private readonly List<Enemy> summoned = new();
        private AttackContext context;
        private CancellationTokenSource cancellation;
        private int next;
        private bool holdingSummons;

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
            ClearSummons();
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
            if (!HasEnragedPatterns || IsEnraged || IsStunned || context.Health.Ratio > enrageHealthRatio) return;
            IsEnraged = true;
            // 하던 공격이 끝난 뒤 2페이즈의 첫 패턴부터 시작한다.
            if (HasEnragedPatterns) next = 0;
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
            HoldSummons(false);
            // 이미 쏜 공격이 보스를 쓰러뜨린 뒤에 날아와 맞지 않게 한다.
            if (!context.Health.IsAlive) context.Projectiles.ShootDownAll();
        }

        /// <summary>이 보스가 불러서 아직 살아 있는 졸개의 수.</summary>
        internal int LivingSummons
        {
            get
            {
                var living = 0;
                foreach (var enemy in summoned)
                    if (enemy && enemy.IsAlive) living++;
                return living;
            }
        }

        /// <summary>이 보스가 부른 졸개. 명령을 끊으면 쉴드를 벗긴다.</summary>
        internal void NoteSummon(Enemy enemy)
        {
            if (!enemy || summoned.Contains(enemy)) return;
            summoned.Add(enemy);
            enemy.Despawned += ForgetSummon;
            if (holdingSummons && enemy.IsAlive) enemy.Hold(true);
        }

        /// <summary>살아있는 졸개의 쉴드만 없앤다. 몸 체력은 그대로 둔다.</summary>
        internal void BreakSummonShields()
        {
            foreach (var enemy in summoned)
                if (enemy && enemy.IsAlive) enemy.Health.ClearShield();
        }

        /// <summary>방패줄을 제자리에 세우거나 다시 걷게 한다.</summary>
        internal void HoldSummons(bool hold)
        {
            holdingSummons = hold;
            foreach (var enemy in summoned)
                if (enemy && enemy.IsAlive) enemy.Hold(hold);
        }

        /// <summary>서 있는 방패줄이 한꺼번에 엄폐물이나 플레이어를 민다.</summary>
        internal void SlamSummons(in AttackContext attackContext, float damageScale)
        {
            var target = attackContext.MeleeTarget;
            if (target == null || !target.IsAlive) return;

            var hit = false;
            var point = attackContext.TargetPoint ? attackContext.TargetPoint.position : transform.position;
            foreach (var enemy in summoned)
            {
                if (!enemy || !enemy.IsAlive) continue;
                var direction = point - enemy.transform.position;
                target.TakeDamage(new DamageInfo(enemy.AttackDamage * damageScale, point, direction, attacker: enemy));
                hit = true;
            }
            if (hit)
                EnemyEvents.RaiseGroundShaken(new GroundShakeInfo(GroundShakeKind.Blast, point, 1f));
        }

        // 풀에서 다시 나온 보스가 걸어오는 동안 분노한 모습으로 보이지 않게 한다.
        private void OnDisable()
        {
            IsEnraged = false;
            holdingSummons = false;
            HoldSummons(false);
            ClearSummons();
        }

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
            var list = IsEnraged && HasEnragedPatterns ? enragedPatterns : patterns;
            while (true)
            {
                var index = next % list.Length;
                next = index + 1;
                var pattern = list[index];
                if (pattern) return pattern;
            }
        }

        private bool HasEnragedPatterns => Array.Exists(enragedPatterns, pattern => pattern);

        private void ForgetSummon(Enemy enemy)
        {
            enemy.Despawned -= ForgetSummon;
            summoned.Remove(enemy);
        }

        private void ClearSummons()
        {
            foreach (var enemy in summoned)
                if (enemy) enemy.Despawned -= ForgetSummon;
            summoned.Clear();
        }

        private float Speed => IsEnraged ? enrageSpeed : 1f;

        private async UniTask StunAsync(CancellationToken token)
        {
            IsStunned = true;
            context.View.SetStunned(true);
            EnemyEvents.RaiseGroundShaken(new GroundShakeInfo(GroundShakeKind.Stagger, transform.position, stunShake));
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
