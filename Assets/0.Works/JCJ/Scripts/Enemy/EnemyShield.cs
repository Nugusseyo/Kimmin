using UnityEngine;

namespace JCJ
{
    /// <summary>맞으면 피해를 본체에 전달하는 방패. 쉴드 피가 있으면 그쪽이 먼저 깎인다. 방패 소품에 콜라이더와 함께 붙인다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class EnemyShield : MonoBehaviour, IDamageable
    {
        private EnemyHealth owner;

        private EnemyHealth Owner => owner ? owner : owner = GetComponentInParent<EnemyHealth>();
        public bool IsAlive => Owner && Owner.IsAlive;

        public void TakeDamage(in DamageInfo info)
        {
            if (Owner) Owner.TakeDamage(info.Through(HitPart.Shield, 1f));
        }
    }
}
