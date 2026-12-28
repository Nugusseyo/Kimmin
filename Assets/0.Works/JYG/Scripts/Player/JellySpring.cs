using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>충격을 받으면 출렁이다가 0으로 돌아오는 스프링.</summary>
    public struct JellySpring
    {
        private Vector3 _velocity;

        public Vector3 Value { get; private set; }

        /// <summary>대략 amount만큼 밀려나도록 충격을 준다.</summary>
        public void Kick(Vector3 amount, float frequency)
        {
            _velocity += amount * (2f * Mathf.PI * frequency);
        }

        /// <param name="frequency">1초에 출렁이는 횟수</param>
        /// <param name="damping">0에 가까울수록 오래 출렁이고, 1이면 출렁이지 않고 돌아온다</param>
        /// <param name="pull">이웃한 스프링이 끌어당기는 힘</param>
        public void Step(float deltaTime, float frequency, float damping, Vector3 pull = default)
        {
            float omega = 2f * Mathf.PI * frequency;
            Vector3 acceleration = omega * omega * (pull - Value) - 2f * damping * omega * _velocity;

            _velocity += acceleration * deltaTime;
            Value += _velocity * deltaTime;
        }
    }
}
