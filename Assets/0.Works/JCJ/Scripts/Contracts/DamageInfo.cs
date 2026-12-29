using UnityEngine;

namespace JCJ
{
    public enum HitPart { Body, WeakPoint, Shield }

    /// <summary>쉴드가 남은 적을 맞혔을 때 피해가 들어가는 방식.</summary>
    public enum ShieldRule
    {
        /// <summary>쉴드가 먼저 깎이고, 다 깎이고 남은 피해만 체력에 들어간다. 쉴드에 막힌 피해는 적의 Shield Reduction만큼 줄어든다.</summary>
        Absorb,
        /// <summary>쉴드를 한 번에 0으로 만들고 피해는 모두 체력에 들어간다.</summary>
        Break,
        /// <summary>쉴드는 그대로 두고 피해가 모두 체력에 들어간다.</summary>
        Ignore,
        /// <summary>Absorb처럼 쉴드가 먼저 깎이지만, 쉴드에 막혀 줄어들지 않고 피해가 온전히 들어간다.</summary>
        Corrode,
        /// <summary>쉴드를 뚫고 체력에 모두 들어가면서, 쉴드도 같은 양만큼 깎는다.</summary>
        Both
    }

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
        /// <summary>쉴드가 남은 적에게 피해가 들어가는 방식.</summary>
        public readonly ShieldRule Shield;
        /// <summary>때린 적. 적이 플레이어나 바리케이드를 때렸을 때만 들어 있다. 이미 쓰러졌을 수 있다.</summary>
        public readonly Enemy Attacker;

        /// <param name="point">맞은 위치. 모르면 비워둔다</param>
        /// <param name="attacker">때린 적. 무기로 적을 때릴 때는 비워둔다</param>
        public DamageInfo(float amount, Vector3? point = null, Vector3 direction = default, float knockback = 0f,
            float goldMultiplier = 1f, ShieldRule shield = ShieldRule.Absorb, Enemy attacker = null)
            : this(amount, point, direction, knockback, goldMultiplier, shield, HitPart.Body, attacker) { }

        private DamageInfo(float amount, Vector3? point, Vector3 direction, float knockback, float goldMultiplier,
            ShieldRule shield, HitPart part, Enemy attacker)
        {
            Amount = amount;
            this.point = point;
            Direction = direction.normalized;
            Knockback = knockback;
            GoldMultiplier = goldMultiplier;
            Shield = shield;
            Part = part;
            Attacker = attacker;
        }

        /// <summary>맞은 위치. 무기가 넘기지 않았으면 대신 쓸 위치를 돌려준다.</summary>
        public Vector3 PointOr(Vector3 fallback) => point ?? fallback;

        /// <summary>쉴드에 막혀 줄어든 것처럼, 피해의 양만 바꾼다.</summary>
        internal DamageInfo WithAmount(float amount) =>
            new DamageInfo(amount, point, Direction, Knockback, GoldMultiplier, Shield, Part, Attacker);

        internal DamageInfo Through(HitPart part, float multiplier) =>
            new DamageInfo(Amount * multiplier, point, Direction, Knockback * Mathf.Min(1f, multiplier), GoldMultiplier, Shield, part,
                Attacker);
    }
}
