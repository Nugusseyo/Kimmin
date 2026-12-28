using UnityEngine;

namespace JCJ
{
    /// <summary>NavMesh 없이 배정된 공격 위치까지 직접 이동한다.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyMover : MonoBehaviour
    {
        private const float ArriveDistance = 0.2f;
        private const float SlotRetryInterval = 0.5f;
        private const float KnockbackDamping = 8f;
        private const float MaxKnockbackSpeed = 15f;
        private const float TurnSpeed = 8f;

        private EnemyData data;
        private Transform target;
        private AttackSlots slots;
        private Vector3 destination;
        private Vector3 knockback;
        private float groundY;
        private float bobTime;
        private float retryTimer;
        private bool hasAttackSlot;

        public bool InAttackPosition { get; private set; }
        public bool IsMoving { get; private set; }
        internal float HeightAboveGround => transform.position.y - groundY;

        public void Begin(EnemyData enemyData, Transform targetPoint, AttackSlots attackSlots)
        {
            data = enemyData;
            target = targetPoint;
            slots = attackSlots;
            knockback = Vector3.zero;
            InAttackPosition = false;
            groundY = transform.position.y;
            bobTime = Random.value * 10f;
            RequestSlot();
            ApplyHeight(transform.position);
        }

        public void End()
        {
            slots?.Release(this);
            slots = null;
            target = null;
            InAttackPosition = IsMoving = false;
        }

        public void AddKnockback(Vector3 direction, float speed)
        {
            if (!data || speed <= 0f) return;
            direction.y = 0f;
            knockback += direction.normalized * (speed * (1f - data.KnockbackResistance));
            knockback = Vector3.ClampMagnitude(knockback, MaxKnockbackSpeed);
        }

        public void Tick(float deltaTime)
        {
            if (slots == null || !target) return;

            if (!hasAttackSlot)
            {
                retryTimer -= deltaTime;
                if (retryTimer <= 0f) RequestSlot();
            }

            var position = transform.position;
            destination.y = position.y;
            IsMoving = HorizontalDistance(position, destination) > ArriveDistance;
            position = Vector3.MoveTowards(position, destination, data.MoveSpeed * deltaTime);
            position += knockback * deltaTime;
            knockback *= Mathf.Exp(-KnockbackDamping * deltaTime);

            bobTime += deltaTime;
            ApplyHeight(position);
            InAttackPosition = hasAttackSlot && HorizontalDistance(position, destination) <= ArriveDistance;
            FaceTarget(deltaTime);
        }

        private void RequestSlot()
        {
            retryTimer = SlotRetryInterval;
            hasAttackSlot = slots.Reserve(this, data.AttackRange, transform.position, out destination);
        }

        private void ApplyHeight(Vector3 position)
        {
            position.y = groundY + data.HoverHeight + Mathf.Sin(bobTime * data.BobFrequency) * data.BobAmplitude;
            transform.position = position;
        }

        private void FaceTarget(float deltaTime)
        {
            var direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction),
                1f - Mathf.Exp(-TurnSpeed * deltaTime));
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
