using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 골드, 점수, 궁극기 게이지, 소리, 타격 연출용 전역 이벤트.
    /// OnEnable에서 구독하고 OnDisable에서 반드시 해제한다.
    /// </summary>
    public static class EnemyEvents
    {
        /// <summary>적이 처치될 때 한 번 발생. 풀 반납, 후퇴, 씬 정리로 사라질 때는 발생하지 않는다.</summary>
        public static event Action<EnemyKilledInfo> Killed;

        /// <summary>적이 나타날 때 발생. 풀에서 재사용된 적도 매번 발생한다.</summary>
        public static event Action<EnemySpawnedInfo> Spawned;

        /// <summary>약점이 아닌 곳을 맞혔을 때 발생. 방패에 막힌 것도 포함한다.</summary>
        public static event Action<BodyHitInfo> BodyHit;

        /// <summary>약점에 피해가 들어갈 때마다 발생.</summary>
        public static event Action<WeakPointHitInfo> WeakPointHit;

        /// <summary>적이 투사체를 쏠 때 발생. 풀에서 재사용된 투사체도 매번 발생한다.</summary>
        public static event Action<ProjectileFiredInfo> ProjectileFired;

        /// <summary>플레이어가 적 투사체를 쏴서 떨어뜨렸을 때 발생.</summary>
        public static event Action<ProjectileShotDownInfo> ProjectileShotDown;

        /// <summary>적이 휘두르거나 쏘는 동작을 시작할 때 발생.</summary>
        public static event Action<EnemyAttackInfo> Attacked;

        /// <summary>보스 착지나 발걸음처럼 땅이 울릴 때 발생.</summary>
        public static event Action<GroundShakeInfo> GroundShaken;

        /// <summary>보스 등장 경고, 분노, 큰 공격처럼 알려야 할 순간에 발생. 보스 처치는 Killed로 온다.</summary>
        public static event Action<BossMomentInfo> BossMoment;

        /// <summary>쓰러진 적이 마지막 말을 말풍선으로 남길 때 발생. 모든 적이 말하지는 않는다.</summary>
        public static event Action<LastWordsInfo> LastWordsSaid;

        internal static void RaiseKilled(in EnemyKilledInfo info) => Killed?.Invoke(info);
        internal static void RaiseSpawned(in EnemySpawnedInfo info) => Spawned?.Invoke(info);
        internal static void RaiseBodyHit(in BodyHitInfo info) => BodyHit?.Invoke(info);
        internal static void RaiseWeakPointHit(in WeakPointHitInfo info) => WeakPointHit?.Invoke(info);
        internal static void RaiseProjectileFired(in ProjectileFiredInfo info) => ProjectileFired?.Invoke(info);
        internal static void RaiseProjectileShotDown(in ProjectileShotDownInfo info) => ProjectileShotDown?.Invoke(info);
        internal static void RaiseAttacked(in EnemyAttackInfo info) => Attacked?.Invoke(info);
        internal static void RaiseGroundShaken(in GroundShakeInfo info) => GroundShaken?.Invoke(info);
        internal static void RaiseBossMoment(in BossMomentInfo info) => BossMoment?.Invoke(info);
        internal static void RaiseLastWordsSaid(in LastWordsInfo info) => LastWordsSaid?.Invoke(info);

        // Domain Reload가 꺼져 있어 이전 플레이의 구독이 남으므로 직접 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Killed = null;
            Spawned = null;
            BodyHit = null;
            WeakPointHit = null;
            ProjectileFired = null;
            ProjectileShotDown = null;
            Attacked = null;
            GroundShaken = null;
            BossMoment = null;
            LastWordsSaid = null;
        }
    }
}
