using System;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>목적지까지 포물선으로 날아간다. 대상이 움직이면 떨어지는 지점도 따라 옮겨진다.</summary>
    public class ArcProjectile : Projectile
    {
        [Tooltip("날아가는 거리에 대한 포물선 최고점 높이의 비율. 0이면 직선")]
        [SerializeField, Min(0f)] private float arcHeightRatio = 0.15f;

        /// <summary>포물선의 높이에 곱하는 배율. Init보다 먼저 정한다.</summary>
        public float ArcScale { get; set; } = 1f;

        private Vector3 _start;
        private Vector3 _destination;
        private float _height;
        private float _duration;
        private float _elapsed;

        public override void Init(float damage, float speed, AimTarget target, float distance, Action onHit)
        {
            base.Init(damage, speed, target, distance, onHit);

            _start = transform.position;
            _destination = target.IsValid ? target.Position : _start + transform.forward * distance;

            // 직선으로 날 때와 같은 시간에 도착한다.
            float length = Vector3.Distance(_start, _destination);
            _height = length * arcHeightRatio * ArcScale;
            _duration = Mathf.Max(Time.fixedDeltaTime, length / Mathf.Max(0.01f, speed));
        }

        protected override Vector3 GetNextPosition()
        {
            if (Target.IsValid) _destination = Target.Position;

            _elapsed += Time.fixedDeltaTime;
            float progress = _elapsed / _duration;

            // 진행도가 1을 넘으면 높이가 음수가 되므로, 목적지에서 맞지 않은 투사체는 그대로 떨어진다.
            return Vector3.LerpUnclamped(_start, _destination, progress)
                + Vector3.up * (4f * _height * progress * (1f - progress));
        }
    }
}
