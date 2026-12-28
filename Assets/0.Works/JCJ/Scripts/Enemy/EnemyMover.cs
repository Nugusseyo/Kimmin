using UnityEngine;

namespace JCJ
{
    /// <summary>NavMesh 없이 배정된 공격 위치까지 직접 이동한다. 다른 적은 EnemyCrowd로 비켜 간다.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyMover : MonoBehaviour
    {
        private const float ArriveDistance = 0.2f;
        private const float SlotRetryInterval = 0.5f;
        private const float KnockbackDamping = 8f;
        private const float MaxKnockbackSpeed = 15f;
        private const float TurnSpeed = 8f;

        private EnemyData data;
        private EnemyContext context;
        private Vector3 destination;
        private Vector3 knockback;
        private Vector3 fleeDirection;
        private float groundY;
        private float bobTime;
        private float strafeTime;
        private float retryTimer;
        private bool hasAttackSlot;
        private bool active;

        public bool InAttackPosition { get; private set; }
        public bool IsMoving { get; private set; }
        internal float MoveSpeed => data.MoveSpeed;
        internal Footprint Footprint { get; private set; }
        internal float HeightAboveGround => transform.position.y - groundY;

        internal void Begin(EnemyData enemyData, in EnemyContext enemyContext, float radius)
        {
            data = enemyData;
            context = enemyContext;
            Footprint = new Footprint(radius, data.HoverHeight > 0f);
            knockback = Vector3.zero;
            InAttackPosition = false;
            groundY = transform.position.y;
            bobTime = Random.value * 10f;
            strafeTime = 0f;
            active = true;
            context.Crowd.Add(this);
            RequestSlot();
            ApplyHeight(transform.position);
        }

        /// <summary>자리를 반납하고 멈춘다. 여러 번 호출해도 안전하다.</summary>
        internal void End()
        {
            if (!active) return;
            active = false;
            context.Slots.Release(this);
            context.Crowd.Remove(this);
            context = default;
            fleeDirection = Horizontal(-transform.forward).normalized;
            InAttackPosition = IsMoving = false;
        }

        internal void AddKnockback(Vector3 direction, float speed)
        {
            if (!active || speed <= 0f) return;
            knockback += Horizontal(direction).normalized * (speed * (1f - data.KnockbackResistance));
            knockback = Vector3.ClampMagnitude(knockback, MaxKnockbackSpeed);
        }

        internal void Tick(float deltaTime)
        {
            if (!active || !context.TargetPoint) return;

            if (!hasAttackSlot)
            {
                retryTimer -= deltaTime;
                if (retryTimer <= 0f) RequestSlot();
            }

            var position = WalkTo(Goal(deltaTime), transform.position, deltaTime);
            position += knockback * deltaTime;
            knockback *= Mathf.Exp(-KnockbackDamping * deltaTime);

            bobTime += deltaTime;
            ApplyHeight(position);
            InAttackPosition = hasAttackSlot
                && Horizontal(position - destination).magnitude <= ArriveDistance + data.StrafeWidth;
            Face(context.TargetPoint.position - transform.position, deltaTime);
        }

        /// <summary>End로 자리를 반납한 뒤, 오던 길로 달아난다.</summary>
        internal void Flee(float deltaTime)
        {
            transform.position += fleeDirection * (data.MoveSpeed * deltaTime);
            Face(fleeDirection, deltaTime);
        }

        private Vector3 WalkTo(Vector3 goal, Vector3 position, float deltaTime)
        {
            var offset = Horizontal(goal - position);
            var distance = offset.magnitude;
            var step = Mathf.Min(data.MoveSpeed * deltaTime, distance);
            IsMoving = distance > ArriveDistance;
            if (!IsMoving) return position + Vector3.ClampMagnitude(offset, step);
            return context.Crowd.PushOut(this, position + context.Crowd.Steer(this, offset / distance) * step);
        }

        // 나는 적은 공격 위치에 도착한 뒤에도 좌우로 오가며 조준을 피한다.
        private Vector3 Goal(float deltaTime)
        {
            if (!InAttackPosition || data.StrafeWidth <= 0f) return destination;
            strafeTime += deltaTime;
            var side = Vector3.Cross(Vector3.up, Horizontal(context.TargetPoint.position - destination).normalized);
            return destination + side * (Mathf.Sin(strafeTime * data.StrafeSpeed / data.StrafeWidth) * data.StrafeWidth);
        }

        private void RequestSlot()
        {
            retryTimer = SlotRetryInterval;
            // 좌우로 오가는 적은 그 폭까지 자리로 잡아야 옆의 적과 부딪히지 않는다.
            var room = new Footprint(Footprint.Radius + data.StrafeWidth, Footprint.Airborne);
            hasAttackSlot = context.Slots.Reserve(this, data.AttackRange, room, transform.position, out destination);
        }

        private void ApplyHeight(Vector3 position)
        {
            position.y = groundY + data.HoverHeight + Mathf.Sin(bobTime * data.BobFrequency) * data.BobAmplitude;
            transform.position = position;
        }

        private void Face(Vector3 direction, float deltaTime)
        {
            // 나는 적은 몸을 숙여 총구가 플레이어를 향하게 한다.
            if (!Footprint.Airborne) direction = Horizontal(direction);
            if (direction.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction),
                1f - Mathf.Exp(-TurnSpeed * deltaTime));
        }

        private static Vector3 Horizontal(Vector3 value) => new Vector3(value.x, 0f, value.z);
    }
}
