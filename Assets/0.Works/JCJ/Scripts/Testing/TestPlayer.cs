using UnityEngine;

namespace JCJ.Testing
{
    /// <summary>플레이어 담당 작업이 합쳐지기 전까지 쓰는 임시 체력.</summary>
    public sealed class TestPlayer : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private float maxHealth = 100f;

        public float Health { get; private set; }
        public bool Invincible { get; set; }
        public bool IsAlive => Health > 0f;

        private void Awake() => Health = maxHealth;

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive || Invincible) return;
            Health = Mathf.Max(0f, Health - info.Amount);
        }
    }
}
