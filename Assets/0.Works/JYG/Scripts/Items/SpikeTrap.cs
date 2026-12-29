using System;
using DG.Tweening;
using JCJ;
using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>던진 침 파편. 바닥에 떨어져 적이 밟기를 기다리다가, 밟히면 가시를 크게 세워 둘레의 적을 찌르고 사라진다.</summary>
    public class SpikeTrap : ArcProjectile
    {
        private const float MaxFallDistance = 100f;

        [Tooltip("던져져서 바닥에 놓일 때까지의 모습. 가시가 튀어나오면 감춘다")]
        [SerializeField] private GameObject model;
        [Tooltip("튀어나오는 가시 묶음. 반지름 1m에 맞춰 만들어 두면, 실제로 닿는 반지름만큼 커진다")]
        [SerializeField] private Transform spikes;
        [Tooltip("바닥에 떨어지는 순간의 파티클. 다 나오면 스스로 사라진다")]
        [SerializeField] private ParticleSystem landEffect;
        [Tooltip("가시가 튀어나오는 순간의 파티클. 가시처럼 반지름 1m에 맞춰 만든다. 다 나오면 스스로 사라진다")]
        [SerializeField] private ParticleSystem burstEffect;

        [Header("가시의 움직임(초)")]
        [SerializeField, Min(0f)] private float riseTime = 0.12f;
        [SerializeField, Min(0f)] private float holdTime = 0.35f;
        [SerializeField, Min(0f)] private float sinkTime = 0.2f;

        private SpikeTrapDataSO _data;
        private bool _isArmed;

        public void Init(SpikeTrapDataSO data, float distance)
        {
            _data = data;
            spikes.gameObject.SetActive(false);
            Init(0f, data.Speed, default, distance, null);
        }

        private void Update()
        {
            if (_isArmed && EnemyQuery.AnyWithin(transform.position, _data.TriggerDistance)) Burst();
        }

        // 적의 몸에 맞으면 그 아래 바닥에 떨어진다. 사이에 있는 다른 적은 지나친다.
        protected override void HitTarget(IDamageable target, RaycastHit hit, Vector3 direction)
        {
            RaycastHit[] hits = Physics.RaycastAll(hit.point, Vector3.down, MaxFallDistance, HitLayers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            RaycastHit ground = Array.Find(hits, below => below.collider.GetComponentInParent<IDamageable>() == null);
            Land(ground.collider != null ? ground.point : hit.point);
        }

        protected override void HitGround(RaycastHit hit)
        {
            Land(hit.point);
        }

        private void Land(Vector3 point)
        {
            transform.SetPositionAndRotation(point, Quaternion.identity);
            Instantiate(landEffect, point, Quaternion.identity);
            _isArmed = true;
        }

        private void Burst()
        {
            _isArmed = false;
            model.SetActive(false);
            spikes.gameObject.SetActive(true);
            Instantiate(burstEffect, transform.position, Quaternion.identity).transform.localScale = Vector3.one * _data.Radius;

            foreach (Enemy enemy in EnemyQuery.FindWithin(transform.position, _data.Radius))
            {
                Vector3 direction = Vector3.ProjectOnPlane(enemy.transform.position - transform.position, Vector3.up);
                enemy.Health.TakeDamage(new DamageInfo(_data.Damage * EnemyQuery.WaveHealth, enemy.AttachPoint.position, direction, _data.Knockback));
            }

            DOTween.Sequence().SetLink(gameObject)
                .Append(spikes.DOScale(_data.Radius, riseTime).From(0f).SetEase(Ease.OutBack))
                .AppendInterval(holdTime)
                .Append(spikes.DOScale(0f, sinkTime).SetEase(Ease.InBack))
                .OnComplete(() => Destroy(gameObject));
        }
    }
}
