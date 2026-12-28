using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>적에게 맞으면 몸에 붙어 빠르게 여러 번 쪼고 떠난다. 쫄 때마다 피해를 준다.</summary>
    // 적이 움직인 다음에 따라가야 몸에서 밀려 보이지 않는다.
    [DefaultExecutionOrder(100)]
    public class Woodpecker : Projectile
    {
        private static readonly int PeckState = Animator.StringToHash("Peck");
        private static readonly int LeaveState = Animator.StringToHash("Leave");
        private static readonly int PeckSpeedParam = Animator.StringToHash("PeckSpeed");

        [SerializeField] private Animator animator;
        [Tooltip("다 쪼고 떠나는 애니메이션. 끝나면 사라진다")]
        [SerializeField] private AnimationClip leaveClip;

        private int _remainingPecks;
        private float _peckInterval;
        private float _nextPeckTime;
        private bool _isPecking;

        private IDamageable _victim;
        private Enemy _enemy;
        private Transform _perch;
        private Vector3 _perchPoint;
        private Quaternion _perchRotation;

        /// <param name="rate">1초에 쪼는 횟수</param>
        public void SetPecks(int count, float rate)
        {
            _remainingPecks = count;
            _peckInterval = 1f / rate;
        }

        protected override void HitTarget(IDamageable target, RaycastHit hit, Vector3 direction)
        {
            _victim = target;
            _enemy = hit.collider.GetComponentInParent<Enemy>();
            if (_enemy != null) _enemy.Despawned += HandleDespawned;

            Perch(hit.collider.transform, hit.point, direction);

            // 쪼기 애니메이션은 부리가 닿은 자세에서 시작하므로, 붙는 순간이 첫 번째 쪼기다.
            animator.SetFloat(PeckSpeedParam, 1f / _peckInterval);
            animator.Play(PeckState, 0, 0f);
            _isPecking = true;
            _nextPeckTime = Time.time;
            Peck();
        }

        private void Update()
        {
            if (!_isPecking) return;

            if (!HasVictim())
            {
                Leave();
                return;
            }

            while (_isPecking && Time.time >= _nextPeckTime) Peck();
        }

        private void LateUpdate()
        {
            if (!_isPecking || _perch == null) return;

            transform.SetPositionAndRotation(_perch.TransformPoint(_perchPoint), _perch.rotation * _perchRotation);
        }

        private void OnDisable()
        {
            if (_enemy != null) _enemy.Despawned -= HandleDespawned;
        }

        // 위아래로 비스듬히 날아왔어도 몸은 똑바로 세워서 붙는다.
        private void Perch(Transform perch, Vector3 point, Vector3 direction)
        {
            Vector3 facing = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (facing.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(facing);
            transform.position = point;

            _perch = perch;
            _perchPoint = perch.InverseTransformPoint(point);
            _perchRotation = Quaternion.Inverse(perch.rotation) * transform.rotation;
        }

        private void Peck()
        {
            _remainingPecks--;
            _nextPeckTime += _peckInterval;
            DealDamage(_victim, transform.position, transform.forward);

            if (_isPecking && (_remainingPecks <= 0 || !HasVictim())) Leave();
        }

        private bool HasVictim()
        {
            if (_perch == null || !_perch.gameObject.activeInHierarchy) return false;

            // 붙어 있던 약점이 부서지거나 닫히면 몸을 이어서 쫀다.
            if (!_victim.IsAlive && _enemy != null) _victim = _enemy.Health;
            return _victim.IsAlive;
        }

        private void Leave()
        {
            _isPecking = false;
            animator.CrossFadeInFixedTime(LeaveState, 0.03f);
            Destroy(gameObject, leaveClip.length);
        }

        // 적은 풀에서 다시 쓰이므로, 사라지는 순간에 떨어지지 않으면 다음에 나타난 적을 따라간다.
        private void HandleDespawned(Enemy enemy)
        {
            if (_isPecking) Leave();
        }
    }
}
