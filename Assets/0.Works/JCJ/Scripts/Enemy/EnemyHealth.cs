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

        public void TakeDamage(in DamageInfo info)
        {
            // NaN도 걸러지도록 부정으로 비교한다.
            if (!IsAlive || !(info.Amount > 0f)) return;

            Current = Mathf.Max(0f, Current - info.Amount);
            Damaged?.Invoke(info);
            if (Current <= 0f) Died?.Invoke();
        }
    }
}
