using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 플레이어 앞 부채꼴에 서로 겹치지 않는 정지 위치를 나눠준다.
    /// 공격 줄이 가득 차면 뒷줄을 대기 위치로 준다.
    /// </summary>
    public sealed class AttackSlots
    {
        private const float RowSpacing = 3f;
        private const int RowCount = 4;

        private readonly struct Reservation
        {
            public readonly Vector3 Point;
            public readonly Footprint Room;

            public Reservation(Vector3 point, Footprint room)
            {
                Point = point;
                Room = room;
            }
        }

        private readonly Dictionary<object, Reservation> reservations = new Dictionary<object, Reservation>();
        private readonly Vector3 center;
        private readonly Quaternion facing;
        private readonly float arcDegrees;
        private readonly float spacing;
        private readonly int minPerRow;

        /// <param name="minPerRow">줄이 짧아 spacing대로는 자리가 모자라도 보장할 자리 수</param>
        public AttackSlots(Vector3 center, Vector3 forward, float arcDegrees, float spacing, int minPerRow = 1)
        {
            this.center = center;
            forward.y = 0f;
            facing = Quaternion.LookRotation(forward);
            this.arcDegrees = arcDegrees;
            this.spacing = spacing;
            this.minPerRow = Mathf.Max(1, minPerRow);
        }

        public int ReservedCount => reservations.Count;

        /// <summary>자리를 배정한다. 바로 공격할 수 있는 자리면 true, 대기 자리면 false.</summary>
        public bool Reserve(object owner, float range, Footprint room, Vector3 position, out Vector3 point)
        {
            Release(owner);
            for (var row = 0; row < RowCount; row++)
            {
                if (!TryFindFree(range + row * RowSpacing, room, position, out point)) continue;
                reservations.Add(owner, new Reservation(point, room));
                return row == 0;
            }

            var direction = position - center;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) direction = facing * Vector3.forward;
            point = center + direction.normalized * (range + RowCount * RowSpacing);
            return false;
        }

        public void Release(object owner) => reservations.Remove(owner);

        private bool TryFindFree(float distance, Footprint room, Vector3 position, out Vector3 point)
        {
            var count = Mathf.Max(minPerRow, Mathf.FloorToInt(arcDegrees * Mathf.Deg2Rad * distance / spacing));
            var best = float.MaxValue;
            point = default;
            for (var i = 0; i < count; i++)
            {
                var angle = ((i + 0.5f) / count - 0.5f) * arcDegrees;
                var candidate = center + facing * Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
                var score = SqrDistance(candidate, position);
                if (score >= best || !IsFree(candidate, room)) continue;
                best = score;
                point = candidate;
            }
            return best < float.MaxValue;
        }

        private bool IsFree(Vector3 candidate, Footprint room)
        {
            foreach (var other in reservations.Values)
            {
                var gap = room.Radius + other.Room.Radius;
                if (room.Blocks(other.Room) && SqrDistance(candidate, other.Point) <= gap * gap) return false;
            }
            return true;
        }

        private static float SqrDistance(Vector3 a, Vector3 b)
        {
            var offset = a - b;
            offset.y = 0f;
            return offset.sqrMagnitude;
        }
    }
}
