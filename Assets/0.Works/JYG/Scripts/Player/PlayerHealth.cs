using System;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>플레이어 체력. JCJ의 적은 IDamageable을 통해 피해를 준다.</summary>
    [DisallowMultipleComponent]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        public event Action Changed;
        public event Action Died;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public float Ratio => Current / maxHealth;
        public bool IsAlive => Current > 0f;

        private void Awake()
        {
            Current = maxHealth;
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive || info.Amount <= 0f) return;

            Current = Mathf.Max(0f, Current - info.Amount);
            Changed?.Invoke();

            if (!IsAlive) Died?.Invoke();
        }
    }
}
