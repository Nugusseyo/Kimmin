using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>조준한 대상과 노리는 부위. 대상이 움직이면 Position도 따라 움직인다.</summary>
    public readonly struct AimTarget
    {
        private readonly IDamageable _damageable;
        private readonly Transform _anchor;
        private readonly Vector3 _localPoint;
        private readonly Vector3 _offset;

        public AimTarget(IDamageable damageable, Transform anchor, Vector3 worldPoint)
        {
            _damageable = damageable;
            _anchor = anchor;
            _localPoint = anchor.InverseTransformPoint(worldPoint);
            _offset = Vector3.zero;
        }

        private AimTarget(AimTarget source, Vector3 offset)
        {
            this = source;
            _offset = offset;
        }

        public bool IsValid => _anchor != null && _anchor.gameObject.activeInHierarchy && _damageable.IsAlive;
        public Vector3 Position => _anchor.TransformPoint(_localPoint) + _offset;

        public void TakeDamage(in DamageInfo info) => _damageable.TakeDamage(info);

        /// <summary>콜라이더가 이 대상의 일부인지. 대상이 적이면 몸통, 약점, 방패가 모두 같은 대상이다.</summary>
        public bool Owns(Collider collider)
        {
            var enemy = _anchor.GetComponentInParent<Enemy>();
            return enemy != null
                ? collider.GetComponentInParent<Enemy>() == enemy
                : collider.GetComponentInParent<IDamageable>() == _damageable;
        }

        /// <summary>같은 대상을 따라가되, 노리는 곳을 worldPoint로 옮긴다.</summary>
        public AimTarget MovedTo(Vector3 worldPoint) => new(this, _offset + worldPoint - Position);
    }
}
