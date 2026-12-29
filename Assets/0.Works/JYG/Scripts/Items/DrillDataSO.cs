using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>드릴. 앞으로 곧게 나아가며 닿는 적을 여러 번 갈아 낸다. 정해진 횟수를 채우면 부서져서, 보스를 혼자 다 깎지는 못한다.</summary>
    [CreateAssetMenu(fileName = "Drill", menuName = "JYG/Item/Drill")]
    public class DrillDataSO : ThrownItemDataSO
    {
        [Header("드릴")]
        [SerializeField] private Drill drillPrefab;
        [field: Tooltip("한 번 갈아 낼 때 주는 피해")]
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 15f;
        [field: Tooltip("모두 합쳐 이만큼 갈아 내면 부서진다. 여러 적을 한꺼번에 갈면 그 수만큼 센다")]
        [field: SerializeField, Min(1)] public int HitCount { get; private set; } = 12;
        [field: Tooltip("갈아 내는 간격(초)")]
        [field: SerializeField, Min(0.01f)] public float HitInterval { get; private set; } = 0.12f;
        [field: Tooltip("적을 가는 동안 나아가는 속도(m/s)")]
        [field: SerializeField, Min(0f)] public float GrindSpeed { get; private set; } = 0.6f;
        [field: Tooltip("적의 몸이 이 거리(m) 안에 있으면 갈아 낸다")]
        [field: SerializeField, Min(0f)] public float Reach { get; private set; } = 0.45f;
        [field: Tooltip("아무도 맞지 않아도 이 거리(m)를 가면 부서진다")]
        [field: SerializeField, Min(1f)] public float MaxDistance { get; private set; } = 40f;

        public override void Throw(Vector3 origin, WeaponAim aim)
        {
            Vector3 direction = Vector3.ProjectOnPlane(aim.AimPoint - origin, Vector3.up);
            Instantiate(drillPrefab, origin, Quaternion.LookRotation(direction)).Init(this, aim.transform.position.y);
        }
    }
}
