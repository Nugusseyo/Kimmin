using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 죽은 몸이 땅에 닿을 때까지의 궤적. 약하게 맞으면 그 자리로 떨어지고,
    /// 세게 맞으면 플레이어 반대쪽으로 포물선을 그리며 날아간다. 아주 세면 한 바퀴 돈다.
    /// </summary>
    internal readonly struct DeathFlight
    {
        private const float LaunchSpeed = 1.5f;
        private const float FlipSpeed = 4f;
        private const float MaxSpeed = 10f;
        private const float Gravity = 24f;
        private const float LeanAngle = 40f;

        private readonly Vector3 start;
        private readonly Quaternion startRotation;
        private readonly Quaternion landRotation;
        private readonly Vector3 travel;
        private readonly Vector3 center;
        private readonly Vector3 spinAxis;
        private readonly float up;
        private readonly float down;
        private readonly bool flips;

        internal readonly float Duration;
        /// <summary>땅 위를 날아가는 속도(m/s). 날아가지 않으면 0.</summary>
        internal Vector3 Velocity => travel / Duration;

        /// <param name="facing">적이 보고 있는 방향. 이쪽에 바리케이드가 있다</param>
        /// <param name="center">몸의 중심(visual 기준). 공중에서 이 점을 중심으로 돈다</param>
        /// <param name="maxTime">이 시간 안에는 반드시 땅에 닿는다</param>
        internal DeathFlight(Transform visual, Vector3 facing, Vector3 center, float fallDistance, Vector3 push,
            float maxTime)
        {
            facing.y = push.y = 0f;
            facing.Normalize();
            // 뒤에서 터진 폭발에 죽어도 바리케이드 쪽으로는 날아오지 않는다.
            push -= facing * Mathf.Max(0f, Vector3.Dot(push, facing));
            var speed = Mathf.Min(push.magnitude, MaxSpeed);
            var launched = speed >= LaunchSpeed;
            var direction = push.normalized;

            start = visual.position;
            startRotation = visual.rotation;
            // 플레이어를 향해 숙이고 날던 적도 땅에는 반듯하게 눕는다.
            landRotation = Quaternion.LookRotation(facing);
            this.center = visual.TransformVector(center);
            travel = launched ? direction * (1.2f + speed * 0.5f) : Vector3.zero;
            spinAxis = Vector3.Cross(Vector3.up, direction);
            flips = speed >= FlipSpeed;

            var hop = launched ? Mathf.Sqrt(2f * Gravity * (0.5f + speed * 0.1f)) : 0f;
            var fall = Mathf.Max(0f, fallDistance);
            var time = (hop + Mathf.Sqrt(hop * hop + 2f * Gravity * fall)) / Gravity;
            up = hop * time;
            down = up + fall;
            Duration = Mathf.Clamp(time, 0.01f, maxTime);
        }

        /// <param name="ratio">날기 시작하면 0, 땅에 닿으면 1</param>
        internal void Pose(Transform visual, float ratio)
        {
            var angle = 0f;
            if (flips) angle = 360f * ratio;
            else if (travel != Vector3.zero) angle = LeanAngle * Mathf.Sin(ratio * Mathf.PI);
            var spin = Quaternion.AngleAxis(angle, spinAxis);
            var height = Vector3.up * (up * ratio - down * ratio * ratio);
            visual.SetPositionAndRotation(start + travel * ratio + height + center - spin * center,
                spin * Quaternion.Slerp(startRotation, landRotation, ratio));
        }
    }
}
