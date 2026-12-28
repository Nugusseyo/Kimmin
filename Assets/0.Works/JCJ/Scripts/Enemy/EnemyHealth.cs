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
        public bool IsAlive => Current > 0f;
        public float Ratio => Max > 0f ? Current / Max : 0f;

        internal void ResetTo(float max)
        {
            Max = max;
            Current = max;
        }

        /// <summary>물러나는 적이 더는 조준되지 않게 한다. 죽은 것이 아니므로 알리지 않는다.</summary>
        internal void Retire() => Current = 0f;

        public void TakeDamage(in DamageInfo info)
        {
            // NaN도 걸러지도록 부정으로 비교한다.
            if (!IsAlive || !(info.Amount > 0f)) return;

            Current = Mathf.Max(0f, Current - info.Amount);
            try
            {
                Damaged?.Invoke(info);
            }
            finally
            {
                // 피격 이벤트를 듣는 다른 코드가 예외를 내도, 체력이 0인 적이 죽지 않고 남지 않게 한다.
                if (Current <= 0f) Died?.Invoke();
            }
        }
    }
}
