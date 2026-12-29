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

        public float Interval => Duration / Volleys;
    }
}
