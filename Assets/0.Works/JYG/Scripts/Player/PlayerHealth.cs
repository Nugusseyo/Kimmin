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
        /// <summary>무적이라 다치지 않고 막아 낸 공격마다 발생한다.</summary>
        public event Action<DamageInfo> Blocked;
        /// <summary>켜져 있는 동안에는 어떤 공격에도 다치지 않는다.</summary>
        public bool IsInvincible { get; set; }
        /// <summary>플레이어 대신 피해를 받는 것. 엄폐하는 동안의 바리케이드가 들어간다.</summary>
        public IDamageable Shelter { get; set; }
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

            if (IsInvincible)
            {
                Blocked?.Invoke(info);
                return;
            }

            if (Shelter != null && Shelter.IsAlive)
            {
                Shelter.TakeDamage(info);
                return;
            }

            Current = Mathf.Max(0f, Current - info.Amount * (1f - DefensePercent / 100f));
            Damaged?.Invoke();
            Changed?.Invoke();

            if (!IsAlive) Died?.Invoke();
        }

        /// <summary>최대 체력을 줄인다. 지금 체력이 그보다 많으면 함께 줄고, 이것으로 죽지는 않는다.</summary>
        public void DecreaseMax(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            maxHealth = Mathf.Max(1f, maxHealth - amount);
            Current = Mathf.Min(Current, maxHealth);
            Changed?.Invoke();
        }
    }
}
