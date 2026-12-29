using System;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>바리케이드의 체력. 근접 적이 때린다. 플레이어의 체력은 JYG의 PlayerHealth가 맡는다.</summary>
    [DisallowMultipleComponent]
    public sealed class BarricadeHealth : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private float max = 100f;

        /// <summary>맞을 때마다 발생.</summary>
        public event Action Damaged;
        /// <summary>다시 쌓여 체력이 늘 때마다 발생.</summary>
        public event Action Repaired;

        public float Max => max;
        public float Current { get; private set; }
        public bool IsAlive => Current > 0f;

        private void Awake() => Current = max;

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive || !(info.Amount > 0f)) return;
            Current = Mathf.Max(0f, Current - info.Amount);
            Damaged?.Invoke();
        }

        /// <summary>체력을 되돌린다. 다 무너진 뒤에도 되돌릴 수 있다.</summary>
        public void Repair(float amount)
        {
            if (Current >= max || !(amount > 0f)) return;
            Current = Mathf.Min(max, Current + amount);
            Repaired?.Invoke();
        }
    }
}
