using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>벌의 궁극기. 맵 전체에 독 안개를 깔아 모든 적을 중독시킨다.</summary>
    [CreateAssetMenu(fileName = "PoisonZone", menuName = "JYG/Ultimate/Poison Zone")]
    public class PoisonZoneDataSO : UltimateDataSO
    {
        [field: Header("독 영역")]
        [field: SerializeField] public PoisonZone ZonePrefab { get; private set; }
        [field: Tooltip("독 안개가 깔려 있는 시간(초)")]
        [field: SerializeField, Min(0f)] public float ZoneDuration { get; private set; } = 2f;
        [field: Tooltip("독이 이어지는 시간(초). 안개 안에 있으면 계속 이 시간으로 되돌아가므로, 안개가 걷힌 뒤에 이만큼 더 이어진다")]
        [field: SerializeField, Min(0f)] public float PoisonDuration { get; private set; } = 3f;
        [field: Tooltip("1초에 깎는 체력. 최대 체력에 대한 비율(%)")]
        [field: SerializeField, Range(0f, 100f)] public float HealthPercent { get; private set; } = 1f;
        [field: Tooltip("1초에 적어도 이만큼은 깎는다. 비율로 구한 값이 이보다 작으면 대신 쓴다")]
        [field: SerializeField, Min(0f)] public float MinDamage { get; private set; } = 20f;
    }
}
