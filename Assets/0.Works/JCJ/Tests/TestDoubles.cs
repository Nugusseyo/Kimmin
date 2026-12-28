using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>맞은 기록을 남기는 플레이어나 엄폐물.</summary>
    public sealed class FakeHealth : MonoBehaviour, IDamageable
    {
        internal float health;

        public List<DamageInfo> Hits { get; } = new List<DamageInfo>();
        public bool IsAlive => health > 0f;

        public void TakeDamage(in DamageInfo info)
        {
            Hits.Add(info);
            health -= info.Amount;
        }
    }

    /// <summary>테스트가 정한 순간에 끝나는 보스 패턴.</summary>
    public sealed class ScriptedPattern : BossPattern
    {
        private UniTaskCompletionSource<bool> running;

        /// <summary>시작할 때마다 받은 빠르기.</summary>
        public List<float> Speeds { get; } = new List<float>();

        public override UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            Speeds.Add(speed);
            running = new UniTaskCompletionSource<bool>();
            return running.Task.AttachExternalCancellation(token);
        }

        /// <param name="completed">플레이어가 저지했으면 false</param>
        public void Finish(bool completed) => running.TrySetResult(completed);
    }

    /// <summary>테스트하는 동안 발생한 EnemyEvents를 순서대로 적어 둔다.</summary>
    public sealed class EventLog : IDisposable
    {
        public readonly List<EnemySpawnedInfo> Spawned = new List<EnemySpawnedInfo>();
        public readonly List<EnemyKilledInfo> Killed = new List<EnemyKilledInfo>();
        public readonly List<BodyHitInfo> BodyHits = new List<BodyHitInfo>();
        public readonly List<WeakPointHitInfo> WeakPointHits = new List<WeakPointHitInfo>();
        public readonly List<EnemyProjectile> Fired = new List<EnemyProjectile>();
        public readonly List<ProjectileShotDownInfo> ShotDown = new List<ProjectileShotDownInfo>();
        public readonly List<EnemyAttackInfo> Attacked = new List<EnemyAttackInfo>();
        public readonly List<BossMoment> Moments = new List<BossMoment>();

        public EventLog()
        {
            EnemyEvents.Spawned += Spawned.Add;
            EnemyEvents.Killed += Killed.Add;
            EnemyEvents.BodyHit += BodyHits.Add;
            EnemyEvents.WeakPointHit += WeakPointHits.Add;
            EnemyEvents.ProjectileFired += OnFired;
            EnemyEvents.ProjectileShotDown += ShotDown.Add;
            EnemyEvents.Attacked += Attacked.Add;
            EnemyEvents.BossMoment += OnMoment;
        }

        public void Dispose()
        {
            EnemyEvents.Spawned -= Spawned.Add;
            EnemyEvents.Killed -= Killed.Add;
            EnemyEvents.BodyHit -= BodyHits.Add;
            EnemyEvents.WeakPointHit -= WeakPointHits.Add;
            EnemyEvents.ProjectileFired -= OnFired;
            EnemyEvents.ProjectileShotDown -= ShotDown.Add;
            EnemyEvents.Attacked -= Attacked.Add;
            EnemyEvents.BossMoment -= OnMoment;
        }

        private void OnFired(ProjectileFiredInfo info) => Fired.Add(info.Projectile);
        private void OnMoment(BossMomentInfo info) => Moments.Add(info.Moment);
    }
}
