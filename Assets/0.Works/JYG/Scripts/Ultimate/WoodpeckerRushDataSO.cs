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
        [field: Tooltip("게이지를 가득 채워 썼을 때 적 하나가 받는 피해의 합. 무기의 쪼기 피해에 이만큼 곱한다")]
        [field: SerializeField, Min(0f)] public float DamageMultiplier { get; private set; } = 40f;
        [field: Tooltip("적에게 붙어 쪼는 시간(초)")]
        [field: SerializeField, Min(0f)] public float PeckTime { get; private set; } = 1.5f;
        [field: Tooltip("적 하나에 붙는 딱따구리 수. 피해의 합은 달라지지 않는다")]
        [field: SerializeField, Min(1)] public int BirdsPerEnemy { get; private set; } = 2;

        [field: Header("강화")]
        [field: Tooltip("강화 한 단계마다 돌격하는 거리(m)와 폭(m)이 늘어나는 양")]
        [field: SerializeField] public Vector2 ReachPerStage { get; private set; } = new(1.5f, 1.5f);
        [field: Tooltip("강화 한 단계마다 떼 전체에서 늘어나는 딱따구리 수")]
        [field: SerializeField, Min(0)] public int FlockPerStage { get; private set; } = 6;
        [field: Tooltip("강화 한 단계마다 적 하나에 더 붙는 딱따구리 수")]
        [field: SerializeField, Min(0)] public int BirdsPerStage { get; private set; } = 1;
        [field: Tooltip("강화 한 단계마다 적 하나가 받는 피해가 늘어나는 비율")]
        [field: SerializeField, Min(0f)] public float DamagePerStage { get; private set; } = 0.1f;
        [field: Tooltip("부착 시간을 끝까지 올렸을 때, 마지막 마리까지 폭풍처럼 이어서 날아오는 시간(초)")]
        [field: SerializeField, Min(0f)] public float StormTime { get; private set; } = 2f;
        [field: Tooltip("부착 시간을 끝까지 올렸을 때 피해에 곱하는 배율")]
        [field: SerializeField, Min(1f)] public float StormDamage { get; private set; } = 1.2f;
        [field: Tooltip("초당 쪼기를 끝까지 올렸을 때 나는 속도에 곱하는 배율")]
        [field: SerializeField, Min(1f)] public float FastSpeed { get; private set; } = 1.6f;
        [field: Tooltip("추가 전이 대상을 끝까지 올렸을 때, 떼가 떠난 뒤에도 한 마리가 남아 쪼는 적의 수. 보스부터 고른다")]
        [field: SerializeField, Min(0)] public int ClingTargets { get; private set; } = 3;

        [field: Header("대장 딱따구리 (쪼기 피해를 끝까지 올렸을 때)")]
        [field: SerializeField, Min(1f)] public float ChiefScale { get; private set; } = 2.2f;
        [field: Tooltip("박치기가 터지는 반지름(m)")]
        [field: SerializeField, Min(0f)] public float ChiefRadius { get; private set; } = 4f;
        [field: Tooltip("박치기에 휘말린 적이 받는 피해. 최대 체력에 대한 비율(%)")]
        [field: SerializeField, Range(0f, 100f)] public float ChiefPercent { get; private set; } = 10f;
        [field: Tooltip("보스가 받는 피해. 최대 체력에 대한 비율(%)")]
        [field: SerializeField, Range(0f, 100f)] public float ChiefBossPercent { get; private set; } = 3f;
        [field: Tooltip("터지는 순간의 파티클. 반지름 1m에 맞춰 만들어 두면 실제 반지름만큼 커진다. 다 나오면 스스로 사라진다")]
        [field: SerializeField] public ParticleSystem ChiefExplosion { get; private set; }
    }
}
