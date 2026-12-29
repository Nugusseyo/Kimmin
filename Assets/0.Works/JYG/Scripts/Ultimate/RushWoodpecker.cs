using System;
using JCJ;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JYG.Weapons
{
    /// <summary>떼 지어 돌격하는 딱따구리. 휘어 날아가 맡은 곳에 부리가 닿으면 앉아서 쫀다. 맡은 곳이 없으면 날아가기만 한다.</summary>
    [RequireComponent(typeof(PeckingBird))]
    public class RushWoodpecker : MonoBehaviour
    {
        // 그사이 적이 다가와 부리가 이미 몸속에 있어도 겉면을 찾을 수 있게, 이만큼 뒤에서부터 검사한다.
        private const float ContactMargin = 0.5f;

        [Tooltip("나는 속도(m/s)")]
        [SerializeField, Min(0.1f)] private float speed = 26f;
        [Tooltip("위나 옆으로 휘어 나는 폭(m). 0이면 똑바로 난다")]
        [SerializeField, Min(0f)] private float bend = 3f;

        /// <summary>나는 속도에 곱하는 배율. 출발하기 전에 정한다.</summary>
        public float SpeedRatio { get; set; } = 1f;

        private PeckingBird _bird;
        private Collider _target;
        private float _peckRate;
        private Func<bool> _peck;

        private Vector3 _start;
        private Vector3 _bendOffset;
        // 맡은 곳이 있으면 그곳을 기준으로 한 위치라서, 적이 움직이면 함께 움직인다.
        private Vector3 _end;
        private float _startTime;
        private float _duration;

        private void Awake()
        {
            _bird = GetComponent<PeckingBird>();
        }

        /// <summary>delay초 뒤에 출발해 end까지 날아갔다가 떠난다.</summary>
        public void Fly(Vector3 end, float delay)
        {
            _end = end;
            Depart(end, delay);
        }

        /// <summary>delay초 뒤에 출발해 적의 target에 앉아서 쫀다.</summary>
        /// <param name="aimPoint">target 안의 노리는 곳. 여기로 날아가다가 겉면에 닿으면 앉는다</param>
        /// <param name="peckRate">1초에 쪼는 횟수</param>
        /// <param name="peck">쫄 때마다 부른다. 더 쫄 것이 없으면 false를 돌려준다</param>
        public void Attack(Enemy enemy, Collider target, Vector3 aimPoint, float delay, float peckRate, Func<bool> peck)
        {
            _bird.Follow(enemy);
            _target = target;
            _peckRate = peckRate;
            _peck = peck;
            _end = target.transform.InverseTransformPoint(aimPoint);
            Depart(aimPoint, delay);
        }

        private void Depart(Vector3 end, float delay)
        {
            _start = transform.position;
            transform.rotation = Quaternion.LookRotation(end - _start);
            // 땅에 파묻히지 않도록 아래로는 휘지 않는다.
            _bendOffset = transform.rotation * new Vector3(Random.Range(-bend, bend), Random.Range(0f, bend));
            _startTime = Time.time + delay;
            _duration = Vector3.Distance(_start, end) / (speed * SpeedRatio);
        }

        private void Update()
        {
            // 앉은 뒤에는 PeckingBird가 움직인다.
            if (_bird.IsPecking || _bird.IsLeaving) return;

            float progress = (Time.time - _startTime) / _duration;
            if (progress <= 0f) return;

            Vector3 previous = transform.position;
            transform.position = GetPosition(Mathf.Min(progress, 1f));
            Vector3 move = transform.position - previous;
            if (move != Vector3.zero) transform.rotation = Quaternion.LookRotation(move);

            if (_target == null)
            {
                if (progress >= 1f) _bird.Leave();
                return;
            }

            if (TryTouch(previous, move, out Vector3 point) || progress >= 1f)
                _bird.StartPecking(_target.transform, point, transform.forward, _peckRate, _peck);
        }

        private Vector3 GetPosition(float progress)
        {
            Vector3 end = _target != null ? _target.transform.TransformPoint(_end) : _end;
            Vector3 middle = (_start + end) * 0.5f + _bendOffset;
            return Vector3.Lerp(Vector3.Lerp(_start, middle, progress), Vector3.Lerp(middle, end, progress), progress);
        }

        /// <summary>이번에 지나온 구간에서 맡은 곳의 겉면에 닿았는지 확인한다.</summary>
        /// <param name="point">닿은 지점. 닿지 않았으면 지금 위치</param>
        private bool TryTouch(Vector3 previous, Vector3 move, out Vector3 point)
        {
            // 적은 Update에서 움직이므로, 콜라이더를 현재 위치로 맞춘 뒤 검사한다.
            Physics.SyncTransforms();
            var ray = new Ray(previous - transform.forward * ContactMargin, transform.forward);
            bool isTouched = _target.Raycast(ray, out RaycastHit hit, move.magnitude + ContactMargin);
            point = isTouched ? hit.point : transform.position;
            return isTouched;
        }
    }
}
