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
    }
}
