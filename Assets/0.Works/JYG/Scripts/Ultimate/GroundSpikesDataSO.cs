using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>고슴도치의 궁극기. 탄창을 다 쏠 때까지 총알 대신, 조준한 적이 있는 거리까지 부채꼴로 바닥에서 가시가 솟는다.</summary>
    [CreateAssetMenu(fileName = "GroundSpikes", menuName = "JYG/Ultimate/Ground Spikes")]
    public class GroundSpikesDataSO : UltimateDataSO
    {
        [field: Header("총")]
        [field: Tooltip("게이지를 가득 채워 썼을 때 늘어나는 공격력의 비율. 0.5면 1.5배가 된다. 게이지를 절반만 썼으면 절반만 늘어난다")]
        [field: SerializeField, Min(0f)] public float DamageBonus { get; private set; } = 0.5f;
        [field: Tooltip("다음 발을 쏠 수 있을 때까지의 시간(초)")]
        [field: SerializeField, Min(0f)] public float FireInterval { get; private set; } = 0.25f;

        [field: Header("가시")]
        [field: SerializeField] public GroundSpikes SpikesPrefab { get; private set; }
        [field: Tooltip("부채꼴로 퍼지는 줄의 수")]
        [field: SerializeField, Min(1)] public int Rows { get; private set; } = 5;
        [field: Tooltip("부채꼴 전체의 각도")]
        [field: SerializeField, Range(0f, 180f)] public float FanAngle { get; private set; } = 60f;
        [field: Tooltip("발밑에서 이만큼 떨어진 곳부터 솟는다(m). 바리케이드를 뚫고 솟지 않게 한다")]
        [field: SerializeField, Min(0f)] public float StartDistance { get; private set; } = 2.6f;
        [field: Tooltip("조준한 곳을 지나 더 뻗는 거리(m). 노린 적의 발밑까지 확실히 닿게 한다")]
        [field: SerializeField, Min(0f)] public float Overshoot { get; private set; } = 1f;
        [field: Tooltip("가까운 곳을 조준해도 이만큼은 뻗는다(m)")]
        [field: SerializeField, Min(0f)] public float MinReach { get; private set; } = 6f;
        [field: Tooltip("먼 곳을 조준해도 이보다 멀리 뻗지 않는다(m)")]
        [field: SerializeField, Min(0f)] public float MaxReach { get; private set; } = 40f;
        [field: Tooltip("1초에 번져 나가는 거리(m)")]
        [field: SerializeField, Min(1f)] public float Speed { get; private set; } = 45f;
    }
}
