using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>스컹크의 궁극기. 정해진 시간 동안 가스가 줄지 않고, 더 멀리 더 빠르게 뿜는다.</summary>
    [CreateAssetMenu(fileName = "Rampage", menuName = "JYG/Ultimate/Rampage")]
    public class RampageDataSO : UltimateDataSO
    {
        [field: Header("폭주")]
        [field: Tooltip("게이지를 가득 채워 썼을 때 이어지는 시간(초). 절반만 썼으면 시간도 절반이다")]
        [field: SerializeField, Min(0f)] public float Duration { get; private set; } = 10f;
        [field: Tooltip("사거리에 곱하는 배율")]
        [field: SerializeField, Min(1f)] public float RangeMultiplier { get; private set; } = 1.5f;
        [field: Tooltip("공격 속도에 곱하는 배율")]
        [field: SerializeField, Min(1f)] public float FireRateMultiplier { get; private set; } = 1.5f;

        [field: Header("강화")]
        [field: Tooltip("강화 한 단계마다 사거리 배율에 더하는 양")]
        [field: SerializeField, Min(0f)] public float RangePerStage { get; private set; } = 0.04f;
        [field: Tooltip("가스 지속 시간을 끝까지 올렸을 때 더 이어지는 시간(초)")]
        [field: SerializeField, Min(0f)] public float LongTime { get; private set; } = 5f;
        [field: Tooltip("분사 반경을 끝까지 올렸을 때 퍼지는 각도에 곱하는 배율")]
        [field: SerializeField, Min(1f)] public float WideSpread { get; private set; } = 1.3f;
        [field: Tooltip("초당 독 피해를 끝까지 올렸을 때, 남은 체력이 이 비율보다 적은 적은 맞는 순간 쓰러진다. 보스는 빼고")]
        [field: SerializeField, Range(0f, 1f)] public float ExecuteRatio { get; private set; } = 0.1f;
    }
}
