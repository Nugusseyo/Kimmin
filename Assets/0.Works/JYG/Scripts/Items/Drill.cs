using JCJ;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>던진 드릴. 허리 높이로 내려와 곧게 나아가다가, 적에게 닿으면 느려지며 잇따라 갈아 낸다.</summary>
    public class Drill : MonoBehaviour
    {
        [Tooltip("나아가는 방향을 축으로 도는 모습")]
        [SerializeField] private Transform model;
        [Tooltip("1초에 도는 각도")]
        [SerializeField] private float spinSpeed = 1800f;

        [Header("높이")]
        [Tooltip("바닥에서 이만큼 떠서 나아간다(m)")]
        [SerializeField, Min(0f)] private float height = 0.9f;
        [Tooltip("던진 손에서 이만큼 나아가는 동안 그 높이로 내려온다(m)")]
        [SerializeField, Min(0.1f)] private float descendDistance = 6f;

        [Header("파티클")]
        [Tooltip("적을 가는 동안에만 튀는 불꽃")]
        [SerializeField] private ParticleSystem sparks;
        [Tooltip("부서지는 순간의 파티클. 다 나오면 스스로 사라진다")]
        [SerializeField] private ParticleSystem breakEffect;

        private DrillDataSO _data;
        private float _startHeight;
        private float _endHeight;
        private float _distance;
        private float _nextHitTime;
        private int _hitCount;

        /// <param name="groundHeight">바닥의 높이</param>
        public void Init(DrillDataSO data, float groundHeight)
        {
            _data = data;
            _startHeight = transform.position.y;
            _endHeight = groundHeight + height;
        }

        private void Update()
        {
            bool isGrinding = EnemyQuery.AnyWithin(transform.position, _data.Reach);
            Move(isGrinding ? _data.GrindSpeed : _data.Speed);

            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.enabled = isGrinding;

            if (isGrinding && Time.time >= _nextHitTime) Grind();
            if (_hitCount >= _data.HitCount || _distance >= _data.MaxDistance) Break();
        }

        private void Move(float speed)
        {
            float step = speed * Time.deltaTime;
            _distance += step;

            Vector3 position = transform.position + transform.forward * step;
            position.y = Mathf.Lerp(_startHeight, _endHeight, _distance / descendDistance);
            transform.position = position;
            model.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
        }

        private void Grind()
        {
            _nextHitTime = Time.time + _data.HitInterval;

            foreach (Enemy enemy in EnemyQuery.FindWithin(transform.position, _data.Reach))
            {
                if (_hitCount >= _data.HitCount) return;

                _hitCount++;
                enemy.Health.TakeDamage(new DamageInfo(_data.Damage * EnemyQuery.WaveHealth, enemy.AttachPoint.position, transform.forward));
            }
        }

        private void Break()
        {
            Instantiate(breakEffect, transform.position, transform.rotation);
            Destroy(gameObject);
        }
    }
}
