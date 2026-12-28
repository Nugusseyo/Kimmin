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
        public event Action Damaged;
        public float DefensePercent { get; private set; }
        public void AddDefense(float percent) => DefensePercent = Mathf.Clamp(DefensePercent + percent,0,80);

        public void IncreaseMax(float amount)
        {
            if (!IsAlive || amount <= 0) return;
            maxHealth += amount;
            Heal(amount);
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke();
        }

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

            Current = Mathf.Max(0f, Current - info.Amount * (1f - DefensePercent / 100f));
            Damaged?.Invoke();
            Changed?.Invoke();

            if (!IsAlive) Died?.Invoke();
        }
    }
}
