using UnityEngine;

namespace JCJ
{
    public enum HitPart { Body, WeakPoint, Shield }

    public readonly struct DamageInfo
    {
        private readonly Vector3? point;

        public readonly float Amount;
        /// <summary>공격이 날아가는 방향(쏜 쪽에서 맞은 쪽으로). 넉백 방향으로 쓰인다.</summary>
        public readonly Vector3 Direction;
        /// <summary>넉백 초기 속도(m/s).</summary>
        public readonly float Knockback;
        /// <summary>거쳐 온 부위. 무기가 정하지 않고 약점과 방패가 본체에 전달할 때 채운다.</summary>
        public readonly HitPart Part;
        /// <summary>이 공격으로 쓰러진 적이 주는 골드의 배수.</summary>
        public readonly float GoldMultiplier;

        /// <param name="point">맞은 위치. 모르면 비워둔다</param>
        public DamageInfo(float amount, Vector3? point = null, Vector3 direction = default, float knockback = 0f,
            float goldMultiplier = 1f)
            : this(amount, point, direction, knockback, goldMultiplier, HitPart.Body) { }

        private DamageInfo(float amount, Vector3? point, Vector3 direction, float knockback, float goldMultiplier, HitPart part)
        {
            Amount = amount;
            this.point = point;
            Direction = direction.normalized;
            Knockback = knockback;
            GoldMultiplier = goldMultiplier;
            Part = part;
        }

        /// <summary>맞은 위치. 무기가 넘기지 않았으면 대신 쓸 위치를 돌려준다.</summary>
        public Vector3 PointOr(Vector3 fallback) => point ?? fallback;

        internal DamageInfo Through(HitPart part, float multiplier) =>
            new DamageInfo(Amount * multiplier, point, Direction, Knockback * Mathf.Min(1f, multiplier), GoldMultiplier, part);
    }
}
