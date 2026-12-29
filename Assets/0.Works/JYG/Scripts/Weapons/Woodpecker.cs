using System;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>적에게 맞으면 몸에 붙어 빠르게 여러 번 쪼고 떠난다. 쫄 때마다 피해를 준다.</summary>
    [RequireComponent(typeof(PeckingBird))]
    public class Woodpecker : Projectile
    {
        private PeckingBird _bird;
        private int _remainingPecks;
        private float _peckRate;

        private IDamageable _victim;
        private Enemy _enemy;

        /// <summary>날아가 적의 몸에 붙은 순간 발생한다.</summary>
        public event Action<Enemy> Landed;

        private void Awake()
        {
            _bird = GetComponent<PeckingBird>();
        }

        /// <param name="rate">1초에 쪼는 횟수</param>
        public void SetPecks(int count, float rate)
        {
            _remainingPecks = count;
            _peckRate = rate;
        }

        protected override void HitTarget(IDamageable target, RaycastHit hit, Vector3 direction)
        {
            _victim = target;
            _enemy = hit.collider.GetComponentInParent<Enemy>();
            if (_enemy != null) _bird.Follow(_enemy);

            _bird.StartPecking(hit.collider.transform, hit.point, direction, _peckRate, Peck);
            if (_enemy != null) Landed?.Invoke(_enemy);
        }

        private bool Peck()
        {
            // 붙어 있던 약점이 부서지거나 닫히면 몸을 이어서 쫀다.
            if (!_victim.IsAlive && _enemy != null) _victim = _enemy.Health;
            if (!_victim.IsAlive) return false;

            DealDamage(_victim, transform.position, transform.forward);
            _remainingPecks--;
            return _remainingPecks > 0;
        }
    }
}
