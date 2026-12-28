using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 플레이어 앞 부채꼴에 정지 위치를 나눠준다.
    /// 공격 줄이 가득 차면 뒷줄을 대기 위치로 준다.
    /// </summary>
    public sealed class AttackSlots
    {
        private const float RowSpacing = 3f;
        private const int RowCount = 4;

        private readonly struct Slot
        {
            public readonly int Band;
            public readonly int Index;
            public Slot(int band, int index) { Band = band; Index = index; }
        }

        private readonly Dictionary<int, object[]> bands = new Dictionary<int, object[]>();
        private readonly Dictionary<object, Slot> owners = new Dictionary<object, Slot>();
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

        public int ReservedCount => owners.Count;

        /// <summary>자리를 배정한다. 바로 공격할 수 있는 자리면 true, 대기 자리면 false.</summary>
        public bool Reserve(object owner, float range, Vector3 position, out Vector3 point)
        {
            Release(owner);
            for (var row = 0; row < RowCount; row++)
                if (TryReserveBand(owner, range + row * RowSpacing, position, out point)) return row == 0;

            var direction = position - center;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) direction = facing * Vector3.forward;
            point = center + direction.normalized * (range + RowCount * RowSpacing);
            return false;
        }

        public void Release(object owner)
        {
            if (owners.Remove(owner, out var slot)) bands[slot.Band][slot.Index] = null;
        }

        private bool TryReserveBand(object owner, float distance, Vector3 position, out Vector3 point)
        {
            var band = Mathf.RoundToInt(distance * 2f);
            distance = band * 0.5f;
            if (!bands.TryGetValue(band, out var occupants))
            {
                var count = Mathf.Max(minPerRow, Mathf.FloorToInt(arcDegrees * Mathf.Deg2Rad * distance / spacing));
                occupants = new object[count];
                bands.Add(band, occupants);
            }

            var best = -1;
            var bestDistance = float.MaxValue;
            point = default;
            for (var i = 0; i < occupants.Length; i++)
            {
                if (occupants[i] != null) continue;
                var candidate = PointAt(distance, i, occupants.Length);
                var offset = candidate - position;
                offset.y = 0f;
                if (offset.sqrMagnitude >= bestDistance) continue;
                best = i;
                bestDistance = offset.sqrMagnitude;
                point = candidate;
            }

            if (best < 0) return false;
            occupants[best] = owner;
            owners.Add(owner, new Slot(band, best));
            return true;
        }

        private Vector3 PointAt(float distance, int index, int count)
        {
            var angle = ((index + 0.5f) / count - 0.5f) * arcDegrees;
            return center + facing * Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
        }
    }
}
