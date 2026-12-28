using System;
using System.Collections.Generic;

namespace JCJ.Tests
{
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
