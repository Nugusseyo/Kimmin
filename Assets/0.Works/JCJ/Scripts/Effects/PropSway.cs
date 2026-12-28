using UnityEngine;

namespace JCJ
{
    /// <summary>망토처럼 늘어진 소품을 흔든다. 걸을 때는 뒤로 들려 더 크게 펄럭인다.</summary>
    [DisallowMultipleComponent]
    public sealed class PropSway : MonoBehaviour
    {
        [Tooltip("이 축을 중심으로 들린다")]
        [SerializeField] internal Vector3 axis = Vector3.right;
        [SerializeField] private float idleAngle = 2f;
        [SerializeField] private float movingAngle = 9f;
        [SerializeField] private float movingLift = 14f;
        [SerializeField, Min(0)] private float frequency = 1.4f;

        private EnemyMover mover;
        private Quaternion rest;
        private float movingAmount;

        private void Awake()
        {
            mover = GetComponentInParent<EnemyMover>();
            rest = transform.localRotation;
        }

        private void LateUpdate()
        {
            movingAmount = Mathf.MoveTowards(movingAmount, mover && mover.IsMoving ? 1f : 0f, Time.deltaTime * 2f);
            var wave = Mathf.Sin(Time.time * frequency * Mathf.PI * 2f);
            var angle = movingLift * movingAmount + wave * Mathf.Lerp(idleAngle, movingAngle, movingAmount);
            transform.localRotation = rest * Quaternion.AngleAxis(angle, axis);
        }
    }
}
