using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>침 파편. 바닥에 던져 두면 적이 밟는 순간 가시가 크게 튀어나와 둘레의 적을 모두 찌른다.</summary>
    [CreateAssetMenu(fileName = "SpikeTrap", menuName = "JYG/Item/Spike Trap")]
    public class SpikeTrapDataSO : ThrownItemDataSO
    {
        [Header("침 파편")]
        [SerializeField] private SpikeTrap trapPrefab;
        [Tooltip("던질 수 있는 거리(m)")]
        [SerializeField, Min(1f)] private float maxDistance = 25f;
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 60f;
        [field: Tooltip("가시가 닿는 반지름(m)")]
        [field: SerializeField, Min(0f)] public float Radius { get; private set; } = 3f;
        [field: Tooltip("적의 몸이 이 거리(m) 안에 들어오면 밟은 것으로 친다")]
        [field: SerializeField, Min(0f)] public float TriggerDistance { get; private set; } = 0.35f;
        [field: Tooltip("찔린 적이 밀려나는 속도(m/s)")]
        [field: SerializeField, Min(0f)] public float Knockback { get; private set; } = 3f;

        public override void Throw(Vector3 origin, WeaponAim aim)
        {
            // 바닥에 놓는 물건이므로, 둘레의 적을 따라가지 않고 조준점이 가리키는 곳에 떨어진다.
            Vector3 offset = Vector3.ClampMagnitude(aim.PointedPosition - origin, maxDistance);
            Instantiate(trapPrefab, origin, Quaternion.LookRotation(offset)).Init(this, offset.magnitude);
        }
    }
}
