using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>적끼리 몸이 겹치지 않게 앞을 막은 적을 비켜 가게 한다.</summary>
    public sealed class EnemyCrowd
    {
        private const float LookAhead = 2.5f;
        private const float MaxSteer = 1.5f;

        private readonly List<EnemyMover> movers = new List<EnemyMover>();

        public int Count => movers.Count;

        internal void Add(EnemyMover mover) => movers.Add(mover);
        internal void Remove(EnemyMover mover) => movers.Remove(mover);

        /// <returns>앞이 막혔으면 옆으로 튼 방향, 비었으면 그대로</returns>
        internal Vector3 Steer(EnemyMover self, Vector3 direction)
        {
            var side = Vector3.Cross(Vector3.up, direction);
            var steer = 0f;
            foreach (var other in movers)
            {
                // 같은 속도 이상으로 앞서가는 적은 막는 것이 아니다.
                if (!Collides(self, other) || (other.IsMoving && other.MoveSpeed >= self.MoveSpeed)) continue;
                var offset = Offset(self.transform.position, other.transform.position);
                var gap = self.Footprint.Radius + other.Footprint.Radius;
                var ahead = Vector3.Dot(offset, direction);
                var lateral = Vector3.Dot(offset, side);
                if (ahead <= 0f || ahead > gap + LookAhead || Mathf.Abs(lateral) >= gap) continue;

                var urgency = (1f - Mathf.Abs(lateral) / gap) * (1f - ahead / (gap + LookAhead));
                steer += lateral > 0f ? -urgency : urgency;
            }
            if (steer == 0f) return direction;
            return (direction + side * Mathf.Clamp(steer * 4f, -MaxSteer, MaxSteer)).normalized;
        }

        /// <summary>이미 겹쳤으면 밀려난 위치를 돌려준다.</summary>
        /// <param name="limit">한 번에 밀려날 수 있는 거리. 겹친 채 나타난 적이 튕겨 나가지 않게 한다</param>
        internal Vector3 PushOut(EnemyMover self, Vector3 position, float limit)
        {
            var pushed = position;
            foreach (var other in movers)
            {
                if (!Collides(self, other)) continue;
                var offset = Offset(other.transform.position, pushed);
                var overlap = self.Footprint.Radius + other.Footprint.Radius - offset.magnitude;
                if (overlap <= 0f) continue;
                // 완전히 같은 자리면 좌우로 갈라지게 한다.
                var away = offset.sqrMagnitude > 0.0001f ? offset.normalized : self.transform.right;
                pushed += away * (overlap * (other.IsMoving ? 0.5f : 1f));
            }
            return position + Vector3.ClampMagnitude(pushed - position, limit);
        }

        private static bool Collides(EnemyMover self, EnemyMover other) =>
            other != self && self.Footprint.Blocks(other.Footprint);

        private static Vector3 Offset(Vector3 from, Vector3 to)
        {
            var offset = to - from;
            offset.y = 0f;
            return offset;
        }
    }
}
