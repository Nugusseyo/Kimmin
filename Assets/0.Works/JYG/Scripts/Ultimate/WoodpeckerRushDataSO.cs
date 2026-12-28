using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>딱따구리의 궁극기. 떼가 돌격해 맵의 모든 쉴드와 열린 부위를 부수고, 앞쪽의 적을 쫀다.</summary>
    [CreateAssetMenu(fileName = "WoodpeckerRush", menuName = "JYG/Ultimate/Woodpecker Rush")]
    public class WoodpeckerRushDataSO : UltimateDataSO
    {
        [field: Header("떼")]
        [field: SerializeField] public RushWoodpecker BirdPrefab { get; private set; }
        [field: Tooltip("쫄 상대가 적어도 이만큼은 날아간다")]
        [field: SerializeField, Min(0)] public int FlockSize { get; private set; } = 20;
        [field: Tooltip("플레이어 뒤로 이만큼 떨어진 곳에서 나타난다(m)")]
        [field: SerializeField, Min(0f)] public float StartDistance { get; private set; } = 5f;
        [field: Tooltip("첫 마리부터 마지막 마리까지 모두 출발하는 데 걸리는 시간(초)")]
        [field: SerializeField, Min(0f)] public float LaunchTime { get; private set; } = 0.35f;
        [field: Tooltip("1초에 쪼는 횟수")]
        [field: SerializeField, Min(0.1f)] public float PeckRate { get; private set; } = 10f;

        [field: Header("쉴드와 부위 파괴 (맵 전체)")]
        [field: Tooltip("쉴드를 이만큼 쪼면 남은 양과 상관없이 깨진다")]
        [field: SerializeField, Min(1)] public int ShieldPecks { get; private set; } = 3;
        [field: Tooltip("열린 부위를 한 번 쫄 때의 피해. 적의 체력 배율만큼 함께 커진다. 부서지거나 닫힐 때까지 쫀다")]
        [field: SerializeField, Min(0.1f)] public float PartDamage { get; private set; } = 25f;

        [field: Header("앞쪽의 적 쪼기")]
        [field: Tooltip("돌격하는 거리(m)")]
        [field: SerializeField, Min(0f)] public float Range { get; private set; } = 14f;
        [field: Tooltip("돌격하는 폭(m)")]
        [field: SerializeField, Min(0f)] public float Width { get; private set; } = 8f;
        [field: Tooltip("게이지를 가득 채워 썼을 때 적 하나가 받는 피해의 합")]
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 120f;
        [field: Tooltip("적에게 붙어 쪼는 시간(초)")]
        [field: SerializeField, Min(0f)] public float PeckTime { get; private set; } = 1.5f;
        [field: Tooltip("적 하나에 붙는 딱따구리 수. 피해의 합은 달라지지 않는다")]
        [field: SerializeField, Min(1)] public int BirdsPerEnemy { get; private set; } = 2;
    }
}
