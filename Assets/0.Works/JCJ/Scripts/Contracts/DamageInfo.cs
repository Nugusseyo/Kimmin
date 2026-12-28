using UnityEngine;

namespace JCJ
{
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector3 Point;
        /// <summary>공격이 날아온 방향. 넉백 방향으로 쓰인다.</summary>
        public readonly Vector3 Direction;
        /// <summary>넉백 초기 속도(m/s).</summary>
        public readonly float Knockback;
        public readonly bool IsWeakPoint;

        public DamageInfo(float amount, Vector3 point = default, Vector3 direction = default,
            float knockback = 0f, bool isWeakPoint = false)
        {
            Amount = amount;
            Point = point;
            Direction = direction;
            Knockback = knockback;
            IsWeakPoint = isWeakPoint;
        }

        public DamageInfo AsWeakPointHit(float multiplier) =>
            new DamageInfo(Amount * multiplier, Point, Direction, Knockback, true);
    }
}
