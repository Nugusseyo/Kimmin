using UnityEngine;

namespace JYG.Weapons
{
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float lifeTime = 3f;

        private float _damage;

        public void Init(float damage, float speed)
        {
            _damage = damage;
            GetComponent<Rigidbody>().linearVelocity = transform.forward * speed;
            Destroy(gameObject, lifeTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            // 투사체끼리는 서로 트리거라서 여기서 걸러진다.
            if (other.isTrigger) return;

            other.GetComponentInParent<IDamageable>()?.TakeDamage(_damage);
            Destroy(gameObject);
        }
    }
}
