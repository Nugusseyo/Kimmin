using System;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>딱따구리의 몸. 한곳에 앉아 정해진 빠르기로 쪼다가 떠난다. 쫄 때마다 무슨 일이 일어나는지는 부르는 쪽이 정한다.</summary>
    // 적이 움직인 다음에 따라가야 몸에서 밀려 보이지 않는다.
    [DefaultExecutionOrder(100)]
    public class PeckingBird : MonoBehaviour
    {
        private static readonly int PeckState = Animator.StringToHash("Peck");
        private static readonly int LeaveState = Animator.StringToHash("Leave");
        private static readonly int PeckSpeedParam = Animator.StringToHash("PeckSpeed");

        // 옮겨 앉을 때 몸이 미끄러지는 빠르기(m/s).
        private const float HopSpeed = 8f;

        /// <summary>어느 딱따구리든 부리로 쫄 때마다 발생한다.</summary>
        public static event Action Pecked;

        [SerializeField] private Animator animator;
        [Tooltip("다 쪼고 떠나는 애니메이션. 끝나면 사라진다")]
        [SerializeField] private AnimationClip leaveClip;

        private Enemy _enemy;
        private Transform _perch;
        private Vector3 _perchPoint;
        private Quaternion _perchRotation;
        // 옮겨 앉는 동안 새 자리에서 떨어져 있는 만큼.
        private Vector3 _hopOffset;
        private Func<bool> _peck;
        private float _peckInterval;
        private float _nextPeckTime;

        public bool IsPecking { get; private set; }
        public bool IsLeaving { get; private set; }

        private bool HasPerch => _perch != null && _perch.gameObject.activeInHierarchy;

        /// <summary>적을 맡는다. 앉은 방패가 깨져 없어지면 몸으로 옮겨 앉고, 그 적이 사라지면 하던 일을 그만두고 떠난다.</summary>
        public void Follow(Enemy enemy)
        {
            _enemy = enemy;
            _enemy.Despawned += HandleDespawned;
        }

        /// <summary>point에 앉아 쪼기 시작한다. 앉은 곳이 움직이면 따라간다.</summary>
        /// <param name="direction">날아온 방향. 이쪽을 보고 앉는다</param>
        /// <param name="rate">1초에 쪼는 횟수</param>
        /// <param name="peck">쫄 때마다 부른다. 더 쫄 것이 없으면 false를 돌려준다</param>
        public void StartPecking(Transform perch, Vector3 point, Vector3 direction, float rate, Func<bool> peck)
        {
            // 위아래로 비스듬히 날아왔어도 몸은 똑바로 세워서 붙는다.
            Vector3 facing = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (facing.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(facing);
            transform.position = point;

            Sit(perch, point);
            _peck = peck;
            _peckInterval = 1f / rate;

            // 쪼기 애니메이션은 부리가 닿은 자세에서 시작하므로, 앉는 순간이 첫 번째 쪼기다.
            animator.SetFloat(PeckSpeedParam, rate);
            animator.Play(PeckState, 0, 0f);
            IsPecking = true;
            _nextPeckTime = Time.time;
            Peck();
        }

        /// <summary>떠나는 애니메이션을 재생하고 사라진다.</summary>
        public void Leave()
        {
            if (IsLeaving) return;

            IsLeaving = true;
            IsPecking = false;
            animator.CrossFadeInFixedTime(LeaveState, 0.03f);
            Destroy(gameObject, leaveClip.length);
        }

        private void Update()
        {
            if (IsPecking && !HasPerch && !TryHopToBody()) Leave();
            while (IsPecking && Time.time >= _nextPeckTime) Peck();
        }

        private void LateUpdate()
        {
            if (!IsPecking || !HasPerch) return;

            _hopOffset = Vector3.MoveTowards(_hopOffset, Vector3.zero, HopSpeed * Time.deltaTime);
            transform.SetPositionAndRotation(_perch.TransformPoint(_perchPoint) + _hopOffset, _perch.rotation * _perchRotation);
        }

        private void OnDisable()
        {
            if (_enemy != null) _enemy.Despawned -= HandleDespawned;
        }

        private void Sit(Transform perch, Vector3 point)
        {
            _perch = perch;
            _perchPoint = perch.InverseTransformPoint(point);
            _perchRotation = Quaternion.Inverse(perch.rotation) * transform.rotation;
        }

        private bool TryHopToBody()
        {
            if (_enemy == null || !_enemy.IsAlive) return false;

            Collider body = WoodpeckerRush.GetBody(_enemy);
            if (body == null) return false;

            Vector3 point = body.ClosestPoint(transform.position);
            _hopOffset = transform.position - point;
            Sit(body.transform, point);
            return true;
        }

        private void Peck()
        {
            _nextPeckTime += _peckInterval;
            Pecked?.Invoke();
            if (!_peck()) Leave();
        }

        // 적은 풀에서 다시 쓰이므로, 사라지는 순간에 떨어지지 않으면 다음에 나타난 적을 따라간다.
        private void HandleDespawned(Enemy enemy)
        {
            Leave();
        }
    }
}
