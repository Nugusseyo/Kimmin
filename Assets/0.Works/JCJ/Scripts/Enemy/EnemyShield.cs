using UnityEngine;

namespace JCJ
{
    /// <summary>맞으면 피해를 줄여 본체에 전달하는 방패. 방패 소품에 콜라이더와 함께 붙인다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class EnemyShield : MonoBehaviour, IDamageable
    {
        [Tooltip("막고도 몸에 들어가는 피해 비율")]
        [SerializeField, Range(0, 1)] internal float damageMultiplier = 0.3f;

        private EnemyHealth owner;

        private EnemyHealth Owner => owner ? owner : owner = GetComponentInParent<EnemyHealth>();
        public bool IsAlive => Owner && Owner.IsAlive;

        public void TakeDamage(in DamageInfo info)
        {
            if (Owner) Owner.TakeDamage(info.Through(HitPart.Shield, damageMultiplier));
        }
    }
}
