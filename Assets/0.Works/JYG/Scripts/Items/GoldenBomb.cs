using System;
using JCJ;
using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>던진 황금 폭탄. 적에게 닿는 순간 터진다. 바닥에 떨어지면 잠시 뒤에 터진다.</summary>
    public class GoldenBomb : ArcProjectile
    {
        /// <summary>어느 황금 폭탄이든 터지는 순간 발생한다.</summary>
        public static event Action<GoldenBombDataSO> Exploded;

        [Tooltip("바닥에 놓일 때 가운데가 떠 있는 높이. 모습의 반지름과 같게 한다")]
        [SerializeField, Min(0f)] private float restHeight = 0.2f;
        [Tooltip("터지는 순간의 파티클. 반지름 1m에 맞춰 만들어 두면, 실제로 닿는 반지름만큼 커진다. 다 나오면 스스로 사라진다")]
        [SerializeField] private ParticleSystem explosionEffect;

        private GoldenBombDataSO _data;
        private bool _isGrounded;
        private float _explodeTime;

        public void Init(GoldenBombDataSO data, AimTarget target, float distance)
        {
            _data = data;
            Init(data.Damage, data.Speed, target, distance, null);
        }

        private void Update()
        {
            if (_isGrounded && (Time.time >= _explodeTime || EnemyQuery.AnyWithin(transform.position, restHeight))) Explode();
        }

        protected override void HitTarget(IDamageable target, RaycastHit hit, Vector3 direction)
        {
            transform.position = hit.point;
            Explode();
        }

        protected override void HitGround(RaycastHit hit)
        {
            transform.position = hit.point + hit.normal * restHeight;
            _isGrounded = true;
            _explodeTime = Time.time + _data.FuseTime;
        }

        private void Explode()
        {
            Vector3 center = transform.position;
            Instantiate(explosionEffect, center, Quaternion.identity).transform.localScale = Vector3.one * _data.Radius;

            foreach (Enemy enemy in EnemyQuery.FindWithin(center, _data.Radius))
            {
                Vector3 point = enemy.AttachPoint.position;
                enemy.Health.TakeDamage(new DamageInfo(_data.Damage * EnemyQuery.WaveHealth, point, point - center, _data.Knockback, _data.GoldMultiplier));
            }

            Exploded?.Invoke(_data);
            Destroy(gameObject);
        }
    }
}
