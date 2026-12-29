using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>강아지의 궁극기. 정해진 시간 동안 가까운 적들에게 한 마리씩 되풀이해 쏜다. 게이지를 절반만 썼으면 피해도 절반이다.</summary>
    [CreateAssetMenu(fileName = "Barrage", menuName = "JYG/Ultimate/Barrage")]
    public class BarrageDataSO : UltimateDataSO
    {
        [field: Header("난사")]
        [field: Tooltip("시작해서 끝날 때까지의 시간(초)")]
        [field: SerializeField, Min(0.1f)] public float Duration { get; private set; } = 5f;
        [field: Tooltip("그동안 쏘는 횟수")]
        [field: SerializeField, Min(1)] public int Volleys { get; private set; } = 5;
        [field: Tooltip("한 번에 노리는 적의 수. 적마다 한 마리씩 쏘고, 적이 모자라면 그만큼 덜 쏜다")]
        [field: SerializeField, Min(1)] public int MaxTargets { get; private set; } = 3;
        [field: Tooltip("시작해서 처음 쏠 때까지의 시간(초)")]
        [field: SerializeField, Min(0f)] public float StartDelay { get; private set; } = 0.4f;
        [field: Tooltip("쏘고 나서 다시 장전하는 시간(초). 쏘는 간격보다 짧아야 한다")]
        [field: SerializeField, Min(0f)] public float ReloadTime { get; private set; } = 0.6f;
        [field: Tooltip("한 번에 여러 마리를 쏠 때 옆 강아지와 떨어져 나가는 거리(m)")]
        [field: SerializeField, Min(0f)] public float MuzzleSpacing { get; private set; } = 0.35f;

        [field: Header("강화")]
        [field: Tooltip("강화 한 단계마다 한 번에 노리는 적이 이만큼 늘어난다")]
        [field: SerializeField, Min(0)] public int TargetsPerStage { get; private set; } = 1;
        [field: Tooltip("폭발 피해를 끝까지 올렸을 때, 가장 가까운 적에게 쏘는 대형 강아지의 크기")]
        [field: SerializeField, Min(1f)] public float BigDogScale { get; private set; } = 1.8f;
        [field: Tooltip("대형 강아지의 피해에 곱하는 배율")]
        [field: SerializeField, Min(1f)] public float BigDogDamage { get; private set; } = 1.5f;
        [field: Tooltip("재장전 시간을 끝까지 올렸을 때 쏘는 횟수. 이어지는 시간은 그대로다")]
        [field: SerializeField, Min(1)] public int ExtraVolleys { get; private set; } = 7;
        [field: Tooltip("포탄 속도를 끝까지 올렸을 때 포물선의 높이에 곱하는 배율. 직접 쏘는 강아지에게도 적용된다")]
        [field: SerializeField, Range(0f, 1f)] public float FastShellArc { get; private set; } = 0.35f;
        [field: Tooltip("포탄 속도를 끝까지 올렸을 때 난사하는 강아지의 속도에 더 곱하는 배율")]
        [field: SerializeField, Min(1f)] public float FastShellSpeed { get; private set; } = 1.4f;
    }
}
