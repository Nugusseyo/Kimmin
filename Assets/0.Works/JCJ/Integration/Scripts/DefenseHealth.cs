using System;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>플레이어와 바리케이드가 함께 쓰는 체력.</summary>
    [DisallowMultipleComponent]
    public sealed class DefenseHealth : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private float max = 500f;

        /// <summary>맞을 때마다 발생.</summary>
        public event Action Damaged;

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
    }
}
