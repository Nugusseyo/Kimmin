using System;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 직선으로 날아가고, 대상이 있으면 방향을 꺾어 따라간다.
    /// 다르게 나는 투사체는 GetNextPosition을, 맞았을 때 다르게 행동하는 투사체는 HitTarget과 HitGround를 override한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float lifeTime = 3f;
        [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;

        [Tooltip("오토에임 대상을 향해 1초에 꺾을 수 있는 각도")]
        [SerializeField, Min(0f)] private float homingTurnSpeed = 360f;

        private Rigidbody _rigidbody;
        private Vector3 _previousPosition;
        private Vector3 _previousTargetPosition;
        private float _damage;
        private float _expireTime;
        private bool _isPassed;
        private bool _isLanded;
        private Action _onHit;

        /// <summary>쉴드가 남은 적을 맞혔을 때 피해가 들어가는 방식.</summary>
        public ShieldRule ShieldRule { get; set; }
        protected AimTarget Target { get; private set; }
        protected float Speed { get; private set; }
        protected LayerMask HitLayers => hitLayers;

        /// <param name="distance">대상이 없을 때 조준한 지점까지의 거리</param>
        public virtual void Init(float damage, float speed, AimTarget target, float distance, Action onHit)
        {
            _damage = damage;
            Speed = speed;
            Target = target;
            _onHit = onHit;
            _previousPosition = transform.position;
            if (target.IsValid) _previousTargetPosition = target.Position;
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.linearVelocity = transform.forward * speed;
            _expireTime = Time.time + lifeTime;
        }

        // 약점과 몸통 콜라이더가 겹쳐 있으므로, 이번 물리 스텝에 지나갈 구간에서 먼저 닿는 쪽을 찾는다.
        // 레이는 콜라이더 안에서 시작하면 맞지 않는다. 그사이 적이 투사체 위로 다가왔을 수 있으므로 직전 위치부터 검사하고,
        // 따라가는 대상이 있으면 대상이 움직인 만큼 시작점을 옮겨 대상이 보기에 지나온 구간을 빠짐없이 검사한다.
        private void FixedUpdate()
        {
            if (_isLanded) return;

            if (Time.time >= _expireTime)
            {
                Destroy(gameObject);
                return;
            }

            // 한 번 놓친 대상은 다시 살아나도(풀 재사용) 따라가지 않는다.
            if (!Target.IsValid) Target = default;

            Vector3 start = _previousPosition;
            if (Target.IsValid)
            {
                Vector3 targetPosition = Target.Position;
                start += targetPosition - _previousTargetPosition;
                _previousTargetPosition = targetPosition;
            }

            Vector3 end = GetNextPosition();
            Vector3 move = end - transform.position;
            Vector3 direction = move.normalized;
            _previousPosition = transform.position;

            if (move != Vector3.zero) transform.rotation = Quaternion.LookRotation(move);
            _rigidbody.linearVelocity = move / Time.fixedDeltaTime;

            // 적은 Update에서 움직이므로, 콜라이더를 현재 위치로 맞춘 뒤 검사한다.
            Physics.SyncTransforms();
            if (!Physics.Linecast(start, end, out RaycastHit hit, hitLayers, QueryTriggerInteraction.Ignore))
                return;

            _isLanded = true;
            _rigidbody.isKinematic = true;
            // 맞은 뒤에 스스로 움직이는 투사체를 물리의 보간이 되돌려 놓지 않게 한다.
            _rigidbody.interpolation = RigidbodyInterpolation.None;

            var target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null && target.IsAlive) HitTarget(target, hit, direction);
            else HitGround(hit);
        }

        /// <summary>살아 있는 대상에 맞았을 때의 행동. 기본은 피해를 한 번 주고 사라진다.</summary>
        protected virtual void HitTarget(IDamageable target, RaycastHit hit, Vector3 direction)
        {
            DealDamage(target, hit.point, direction);
            Destroy(gameObject);
        }

        /// <summary>바닥이나 벽처럼 피해를 받지 않는 것에 맞았을 때의 행동. 기본은 그대로 사라진다.</summary>
        protected virtual void HitGround(RaycastHit hit)
        {
            Destroy(gameObject);
        }

        protected void DealDamage(IDamageable target, Vector3 point, Vector3 direction)
        {
            target.TakeDamage(new DamageInfo(_damage, point, direction, shield: ShieldRule));
            _onHit?.Invoke();
        }

        /// <summary>다음 물리 스텝에 있을 위치를 구한다.</summary>
        protected virtual Vector3 GetNextPosition()
        {
            Vector3 direction = transform.forward;
            float distance = Speed * Time.fixedDeltaTime;

            if (Target.IsValid && !_isPassed)
            {
                Vector3 toTarget = Target.Position - transform.position;
                direction = Vector3.RotateTowards(direction, toTarget, homingTurnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);

                // 퍼진 탄은 대상 옆을 지나갈 수 있다. 노린 곳을 지나면 되돌아오지 않고 직진한다.
                _isPassed = toTarget.magnitude <= distance;
            }

            return transform.position + direction * distance;
        }
    }
}
