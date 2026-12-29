using System;
using UnityEngine;

namespace JCJ
{
    [DisallowMultipleComponent]
    public sealed class EnemyHealth : MonoBehaviour, IDamageable
    {
        // 풀에서 재사용되므로 밖에서는 구독이 정리되는 Enemy.Died나 EnemyEvents를 쓴다.
        internal event Action<DamageInfo> Damaged;
        internal event Action Died;

        public float Max { get; private set; }
        public float Current { get; private set; }
        public float ShieldMax { get; private set; }
        public float ShieldCurrent { get; private set; }
        public bool IsAlive => Current > 0f;
        public float Ratio => Max > 0f ? Current / Max : 0f;
        public float ShieldRatio => ShieldMax > 0f ? ShieldCurrent / ShieldMax : 0f;
        public bool HasShield => ShieldMax > 0f;
        /// <summary>이번 피해가 쉴드에 들어갔는지. 체력바가 잔상을 고를 때 쓴다.</summary>
        public bool LastHitAbsorbedByShield { get; private set; }
        /// <summary>이번 피해로 쉴드가 다 깨졌는지.</summary>
        public bool LastHitBrokeShield { get; private set; }
        /// <summary>맞기 직전의 체력 비율. 체력바 잔상의 시작점.</summary>
        public float RatioBeforeHit { get; private set; } = 1f;
        /// <summary>맞기 직전의 쉴드 비율.</summary>
        public float ShieldRatioBeforeHit { get; private set; }

        private float shieldReduction;

        /// <param name="reduction">쉴드에 막히는 피해가 줄어드는 비율(0~1)</param>
        internal void ResetTo(float max, float shield = 0f, float reduction = 0f)
        {
            shieldReduction = reduction;
            Max = max;
            Current = max;
            ShieldMax = Mathf.Max(0f, shield);
            ShieldCurrent = ShieldMax;
            LastHitAbsorbedByShield = LastHitBrokeShield = false;
            RatioBeforeHit = 1f;
            ShieldRatioBeforeHit = ShieldMax > 0f ? 1f : 0f;
        }

        /// <summary>쉴드만 없앤다. 몸 체력과 피격 연출은 건드리지 않는다.</summary>
        internal void ClearShield() => ShieldCurrent = 0f;

        /// <summary>물러나는 적이 더는 조준되지 않게 한다. 죽은 것이 아니므로 알리지 않는다.</summary>
        internal void Retire()
        {
            Current = 0f;
            ShieldCurrent = 0f;
        }

        public void TakeDamage(in DamageInfo info)
        {
            // NaN도 걸러지도록 부정으로 비교한다.
            if (!IsAlive || !(info.Amount > 0f)) return;

            RatioBeforeHit = Ratio;
            ShieldRatioBeforeHit = ShieldRatio;
            LastHitBrokeShield = false;

            var remaining = info.Amount;
            if (info.Shield == ShieldRule.Break && ShieldCurrent > 0f)
            {
                ShieldCurrent = 0f;
                LastHitBrokeShield = true;
            }
            if (info.Shield == ShieldRule.Both && ShieldCurrent > 0f)
            {
                ShieldCurrent = Mathf.Max(0f, ShieldCurrent - remaining);
                LastHitBrokeShield = ShieldCurrent <= 0f;
            }

            LastHitAbsorbedByShield = info.Shield is ShieldRule.Absorb or ShieldRule.Corrode && ShieldCurrent > 0f;
            var dealt = remaining;
            if (LastHitAbsorbedByShield)
            {
                // 쉴드를 깨고 남은 피해는 줄이지 않는다.
                var passed = info.Shield == ShieldRule.Corrode ? 1f : 1f - shieldReduction;
                var absorbed = Mathf.Min(ShieldCurrent, remaining * passed);
                ShieldCurrent -= absorbed;
                remaining = ShieldCurrent > 0f ? 0f : Mathf.Max(0f, remaining - absorbed / passed);
                dealt = absorbed + remaining;
                LastHitBrokeShield = ShieldCurrent <= 0f;
            }

            if (remaining > 0f) Current = Mathf.Max(0f, Current - remaining);
            try
            {
                // 화면의 피해 숫자가 실제로 깎인 양과 같도록, 줄어든 피해를 알린다.
                Damaged?.Invoke(dealt < info.Amount ? info.WithAmount(dealt) : info);
            }
            finally
            {
                // 피격 이벤트를 듣는 다른 코드가 예외를 내도, 체력이 0인 적이 죽지 않고 남지 않게 한다.
                if (Current <= 0f) Died?.Invoke();
            }
        }
    }
}
