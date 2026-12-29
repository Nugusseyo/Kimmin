using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 플레이어에게 날아가는 투사체. 쏴서 격추하지 않으면 반드시 맞는다.
    /// 휘는 정도를 주면 바깥으로 퍼졌다가 플레이어에게 모인다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class EnemyProjectile : MonoBehaviour, IDamageable
    {
        // 여러 발 맞혀야 하는 투사체는 맞을수록 이 비율까지 작아져, 깎이고 있음을 보여준다.
        private const float WornScale = 0.6f;

        [Tooltip("이만큼 맞으면 격추된다. 1이면 어떤 무기든 한 발")]
        [SerializeField, Min(0.01f)] private float maxHealth = 1f;
        [Tooltip("앞면에 과녁이 있어 그 위에 조준 표시 UI를 띄운다")]
        [SerializeField] internal bool hasTarget = true;
        [Header("격추 판정: 멀리 있어 작게 보일수록 넓어진다")]
        [SerializeField, Min(0.05f)] private float minShotRadius = 0.6f;
        [SerializeField, Min(0.05f)] private float maxShotRadius = 0.95f;
        [SerializeField, Min(0)] private float shotRadiusPerMeter = 0.05f;

        private SphereCollider shotCollider;
        private EnemyTint tint;
        private Vector3 baseScale;
        private Transform targetPoint;
        private IDamageable target;
        private Action<EnemyProjectile> finished;
        private Enemy attacker;
        private Vector3 origin;
        private Vector3 bend;
        private float speed;
        private float damage;
        private float health;
        private float progress;

        public bool IsAlive => finished != null && health > 0f;
        /// <summary>격추까지 남은 체력 비율.</summary>
        public float HealthRatio => Mathf.Clamp01(health / maxHealth);
        /// <summary>발사된 곳에서 플레이어까지 온 정도(0~1). 1이면 맞는다.</summary>
        public float Progress => progress;
        /// <summary>날아가는 투사체마다 다른 0~1 값. 표시의 박자를 어긋내는 데 쓴다.</summary>
        internal float Phase => Mathf.Repeat(origin.x * 0.37f + origin.y * 0.61f + origin.z * 0.23f, 1f);

        /// <param name="curve">날아가는 도중 바깥으로 가장 멀리 벌어지는 정도</param>
        internal void Launch(Transform aimPoint, IDamageable damageTarget, float flySpeed, float amount, Vector3 curve,
            Action<EnemyProjectile> onFinished, Enemy shooter = null)
        {
            targetPoint = aimPoint;
            target = damageTarget;
            speed = flySpeed;
            damage = amount;
            bend = curve;
            finished = onFinished;
            attacker = shooter;
            origin = transform.position;
            health = maxHealth;
            if (tint == null)
            {
                tint = new EnemyTint(transform, null);
                baseScale = transform.localScale;
            }
            tint.Reset();
            transform.localScale = baseScale;
            progress = 0f;
            Face(PositionAt(0.02f) - origin);
            UpdateShotRadius();
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive || !(info.Amount > 0f)) return;
            health -= info.Amount;
            if (health <= 0f)
            {
                ShootDown();
                return;
            }
            tint.Flash();
            transform.localScale = baseScale * Mathf.Lerp(WornScale, 1f, HealthRatio);
        }

        internal void ShootDown()
        {
            EnemyEvents.RaiseProjectileShotDown(new ProjectileShotDownInfo(transform.position, baseScale.x));
            Finish();
        }

        private void Update() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            if (!IsAlive) return;
            if (!targetPoint)
            {
                Finish();
                return;
            }

            tint.Tick(deltaTime);
            progress += speed * deltaTime / Mathf.Max(0.1f, Vector3.Distance(origin, targetPoint.position));
            var from = transform.position;
            var to = PositionAt(Mathf.Min(1f, progress));
            transform.position = to;
            Face(to - from);
            UpdateShotRadius();
            if (progress < 1f) return;

            if (target.IsAlive) target.TakeDamage(new DamageInfo(damage, to, (to - origin).normalized, attacker: attacker));
            Finish();
        }

        private void OnDisable()
        {
            finished = null;
            attacker = null;
            target = null;
            targetPoint = null;
        }

        private Vector3 PositionAt(float ratio) =>
            Vector3.Lerp(origin, targetPoint.position, ratio) + bend * (4f * ratio * (1f - ratio));

        private void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude > 0.000001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        private void UpdateShotRadius()
        {
            if (!shotCollider) shotCollider = GetComponent<SphereCollider>();
            var distance = Vector3.Distance(transform.position, targetPoint.position);
            shotCollider.radius = Mathf.Clamp(distance * shotRadiusPerMeter, minShotRadius, maxShotRadius);
        }

        private void Finish()
        {
            var callback = finished;
            finished = null;
            callback?.Invoke(this);
        }
    }
}
