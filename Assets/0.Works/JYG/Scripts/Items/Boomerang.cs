using System.Collections.Generic;
using JCJ;
using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>던진 부메랑. 적을 맞히면 가장 가까운 다른 적에게 휘어 날아가며, 정해진 횟수만큼 튕기거나 갈 곳이 없으면 사라진다.</summary>
    public class Boomerang : Projectile
    {
        [Tooltip("빙글빙글 도는 모습")]
        [SerializeField] private Transform model;
        [Tooltip("1초에 도는 각도")]
        [SerializeField] private float spinSpeed = 1400f;
        [Tooltip("튕겨 가는 길이 옆으로 휘는 정도. 가는 거리에 대한 비율이다")]
        [SerializeField, Min(0f)] private float curveRatio = 0.3f;
        [Tooltip("적을 맞히는 순간의 파티클. 다 나오면 스스로 사라진다")]
        [SerializeField] private ParticleSystem hitEffect;
        [Tooltip("다 튕기고 사라지는 순간의 파티클. 다 나오면 스스로 사라진다")]
        [SerializeField] private ParticleSystem vanishEffect;

        private BoomerangDataSO _data;
        private Enemy _bounceTarget;
        private Vector3 _bounceStart;
        private Vector3 _curve;
        private float _bounceLength;
        private float _progress;
        private int _bounceCount;

        public void Init(BoomerangDataSO data, AimTarget target, float distance)
        {
            _data = data;
            Init(data.Damage * EnemyQuery.WaveHealth, data.Speed, target, distance, null);
        }

        private void Update()
        {
            model.Rotate(0f, spinSpeed * Time.deltaTime, 0f);
            if (_bounceTarget != null) FlyToBounceTarget();
        }

        protected override void HitTarget(IDamageable target, RaycastHit hit, Vector3 direction)
        {
            transform.position = hit.point;
            DealDamage(target, hit.point, direction);
            Instantiate(hitEffect, hit.point, Quaternion.identity);
            Bounce(hit.collider.GetComponentInParent<Enemy>());
        }

        protected override void HitGround(RaycastHit hit)
        {
            transform.position = hit.point;
            Vanish();
        }

        /// <param name="from">방금 맞힌 적. 이 적에게는 바로 되돌아가지 않는다</param>
        private void Bounce(Enemy from)
        {
            Vector3 position = transform.position;
            List<Enemy> nearest = EnemyQuery.FindNearest(position, 1,
                enemy => enemy != from && Vector3.Distance(enemy.AttachPoint.position, position) <= _data.BounceRange);

            if (_bounceCount >= _data.MaxBounces || nearest.Count == 0)
            {
                Vanish();
                return;
            }

            _bounceCount++;
            _bounceTarget = nearest[0];
            _bounceStart = position;
            _progress = 0f;

            Vector3 path = _bounceTarget.AttachPoint.position - position;
            _bounceLength = Mathf.Max(0.1f, path.magnitude);
            // 튕길 때마다 번갈아 반대쪽으로 휜다.
            float side = _bounceCount % 2 == 0 ? 1f : -1f;
            _curve = Vector3.Cross(Vector3.up, path) * (curveRatio * side);
        }

        private void FlyToBounceTarget()
        {
            // 가는 동안 쓰러졌으면 그 자리에서 다음으로 가까운 적을 찾는다. 헛걸음은 튕긴 횟수로 세지 않는다.
            if (!_bounceTarget.IsAlive)
            {
                Enemy lost = _bounceTarget;
                _bounceTarget = null;
                _bounceCount--;
                Bounce(lost);
                return;
            }

            _progress += _data.Speed * Time.deltaTime / _bounceLength;
            float time = Mathf.Min(1f, _progress);
            Vector3 end = _bounceTarget.AttachPoint.position;
            transform.position = Vector3.Lerp(_bounceStart, end, time) + _curve * (4f * time * (1f - time));
            if (time < 1f) return;

            Enemy target = _bounceTarget;
            _bounceTarget = null;
            DealDamage(target.Health, end, end - _bounceStart);
            Instantiate(hitEffect, end, Quaternion.identity);
            Bounce(target);
        }

        private void Vanish()
        {
            Instantiate(vanishEffect, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
