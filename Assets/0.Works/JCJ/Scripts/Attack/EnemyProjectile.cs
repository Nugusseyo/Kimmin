using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>직선으로 날아가는 투사체. 플레이어가 쏴서 격추할 수 있다.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyProjectile : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private float maxHealth = 10f;
        [SerializeField, Min(0.05f)] private float hitRadius = 0.6f;
        [SerializeField, Min(0.1f)] private float lifetime = 8f;

        private Transform targetPoint;
        private IDamageable target;
        private Action<EnemyProjectile> finished;
        private Vector3 velocity;
        private float damage;
        private float health;
        private float timer;

        public bool IsAlive => finished != null && health > 0f;

        internal void Launch(Transform aimPoint, IDamageable damageTarget, float speed, float amount,
            Action<EnemyProjectile> onFinished)
        {
            targetPoint = aimPoint;
            target = damageTarget;
            damage = amount;
            finished = onFinished;
            health = maxHealth;
            timer = lifetime;
            velocity = (aimPoint.position - transform.position).normalized * speed;
            if (velocity.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(velocity);
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive) return;
            health -= info.Amount;
            if (health <= 0f) Finish();
        }

        private void Update()
        {
            if (!IsAlive) return;

            timer -= Time.deltaTime;
            if (timer <= 0f || !targetPoint)
            {
                Finish();
                return;
            }

            var from = transform.position;
            var to = from + velocity * Time.deltaTime;
            transform.position = to;
            // 프레임이 길어도 목표를 통과하지 않도록 이동 구간 전체로 판정한다.
            if (SqrDistanceToSegment(targetPoint.position, from, to) > hitRadius * hitRadius) return;

            target.TakeDamage(new DamageInfo(damage, to, velocity.normalized));
            Finish();
        }

        private void OnDisable()
        {
            finished = null;
            target = null;
            targetPoint = null;
        }

        private void Finish()
        {
            var callback = finished;
            finished = null;
            callback?.Invoke(this);
        }

        private static float SqrDistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            var segment = b - a;
            var length = segment.sqrMagnitude;
            var t = length > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, segment) / length) : 0f;
            return (a + segment * t - point).sqrMagnitude;
        }
    }
}
