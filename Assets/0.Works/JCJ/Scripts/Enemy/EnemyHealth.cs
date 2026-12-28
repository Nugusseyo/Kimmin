using System;
using UnityEngine;

namespace JCJ
{
    [DisallowMultipleComponent]
    public sealed class EnemyHealth : MonoBehaviour, IDamageable
    {
        public event Action<DamageInfo> Damaged;
        public event Action Died;

        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsAlive => Current > 0f;
        public float Ratio => Max > 0f ? Current / Max : 0f;

        public void ResetTo(float max)
        {
            Max = max;
            Current = max;
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive || info.Amount <= 0f) return;

            Current = Mathf.Max(0f, Current - info.Amount);
            Damaged?.Invoke(info);
            if (Current <= 0f) Died?.Invoke();
        }
    }
}
