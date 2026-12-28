using System;
using UnityEngine;

namespace JCJ
{
    public readonly struct EnemyKilledInfo
    {
        public readonly int Gold;
        public readonly Vector3 Position;
        public readonly EnemyData Data;

        public EnemyKilledInfo(int gold, Vector3 position, EnemyData data)
        {
            Gold = gold;
            Position = position;
            Data = data;
        }
    }

    public readonly struct WeakPointHitInfo
    {
        public readonly EnemyWeakPoint WeakPoint;
        /// <summary>약점 배율이 적용된 피해량.</summary>
        public readonly float Damage;
        public readonly Vector3 Position;
        /// <summary>이번 공격으로 약점이 파괴됐는지.</summary>
        public readonly bool Broke;
        /// <summary>이번 공격으로 적이 죽었는지.</summary>
        public readonly bool Killed;

        public WeakPointHitInfo(EnemyWeakPoint weakPoint, float damage, Vector3 position, bool broke, bool killed)
        {
            WeakPoint = weakPoint;
            Damage = damage;
            Position = position;
            Broke = broke;
            Killed = killed;
        }
    }

    public readonly struct BodyHitInfo
    {
        /// <summary>약점이 아닌 몸통에 들어간 피해량.</summary>
        public readonly float Damage;
        public readonly Vector3 Position;

        public BodyHitInfo(float damage, Vector3 position)
        {
            Damage = damage;
            Position = position;
        }
    }

    public readonly struct ShoutInfo
    {
        public readonly Vector3 Position;
        public readonly bool IsBoss;

        public ShoutInfo(Vector3 position, bool isBoss)
        {
            Position = position;
            IsBoss = isBoss;
        }
    }

    public readonly struct GroundShakeInfo
    {
        public readonly Vector3 Position;
        /// <summary>0~1. 보스 착지가 1, 발걸음은 그보다 약하다.</summary>
        public readonly float Strength;

        public GroundShakeInfo(Vector3 position, float strength)
        {
            Position = position;
            Strength = strength;
        }
    }

    /// <summary>
    /// 골드, 점수, 궁극기 게이지, 타격 연출용 전역 이벤트.
    /// OnEnable에서 구독하고 OnDisable에서 반드시 해제한다.
    /// </summary>
    public static class EnemyEvents
    {
        /// <summary>적이 처치될 때 한 번 발생. 풀 반납이나 씬 정리로 사라질 때는 발생하지 않는다.</summary>
        public static event Action<EnemyKilledInfo> Killed;

        /// <summary>약점에 피해가 들어갈 때마다 발생. 효과음이나 화면 흔들림에도 쓸 수 있다.</summary>
        public static event Action<WeakPointHitInfo> WeakPointHit;

        /// <summary>보스 착지나 발걸음처럼 땅이 울릴 때 발생. 화면 흔들림, 진동, 효과음에 쓴다.</summary>
        public static event Action<GroundShakeInfo> GroundShaken;

        /// <summary>약점이 아닌 곳을 맞혔을 때 발생. 약점은 WeakPointHit만 발생한다.</summary>
        public static event Action<BodyHitInfo> BodyHit;

        /// <summary>확성기를 든 적이 외칠 때 발생.</summary>
        public static event Action<ShoutInfo> Shouted;

        internal static void RaiseBodyHit(in BodyHitInfo info) => BodyHit?.Invoke(info);

        internal static void RaiseShouted(in ShoutInfo info) => Shouted?.Invoke(info);

        internal static void RaiseGroundShaken(in GroundShakeInfo info) => GroundShaken?.Invoke(info);

        internal static void RaiseWeakPointHit(in WeakPointHitInfo info) => WeakPointHit?.Invoke(info);

        internal static void RaiseKilled(in EnemyKilledInfo info) => Killed?.Invoke(info);

        // Domain Reload가 꺼져 있어 이전 플레이의 구독이 남으므로 직접 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Killed = null;
            WeakPointHit = null;
            GroundShaken = null;
            BodyHit = null;
            Shouted = null;
        }
    }
}
