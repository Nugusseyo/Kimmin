using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 고슴도치의 궁극기. 정해진 시간 동안 총알 대신, 조준한 적이 있는 거리까지 부채꼴로 바닥에서 가시가 솟는다.
    /// 그동안 플레이어는 몸에 가시를 둘러 다치지 않고, 때린 적이 되찔린다.
    /// </summary>
    [CreateAssetMenu(fileName = "GroundSpikes", menuName = "JYG/Ultimate/Ground Spikes")]
    public class GroundSpikesDataSO : UltimateDataSO
    {
        [field: Header("시간")]
        [field: Tooltip("이어지는 시간(초). 게이지를 절반만 썼어도 같다")]
        [field: SerializeField, Min(0f)] public float Duration { get; private set; } = 5f;

        [field: Header("총")]
        [field: Tooltip("게이지를 가득 채워 썼을 때 늘어나는 공격력의 비율. 0.5면 1.5배가 된다. 게이지를 절반만 썼으면 절반만 늘어난다")]
        [field: SerializeField, Min(0f)] public float DamageBonus { get; private set; } = 0.5f;
        [field: Tooltip("바닥 가시 하나의 피해. 산탄 한 발이 모두 맞았을 때의 피해에 이만큼 곱한다")]
        [field: SerializeField, Min(0f)] public float DamageRatio { get; private set; } = 0.2f;
        [field: Tooltip("다음 발을 쏠 수 있을 때까지의 시간(초)")]
        [field: SerializeField, Min(0f)] public float FireInterval { get; private set; } = 0.25f;

        [field: Header("몸에 두른 가시")]
        [field: Tooltip("플레이어를 때린 적이 되찔리는 피해. 산탄 한 발이 모두 맞았을 때의 피해에 이만큼 곱한다")]
        [field: SerializeField, Min(0f)] public float CounterRatio { get; private set; } = 0.5f;
        [field: Tooltip("같은 적은 이 시간(초)에 한 번만 되찔린다. 보스가 한꺼번에 쏜 여러 발이 모두 보스에게 돌아가지 않게 한다")]
        [field: SerializeField, Min(0f)] public float CounterInterval { get; private set; } = 0.5f;

        [field: Header("바닥 가시")]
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

        [field: Header("강화")]
        [field: Tooltip("강화 한 단계마다 더 이어지는 시간(초). 한 무기를 다섯 번 강화할 때마다 한 단계다")]
        [field: SerializeField, Min(0f)] public float TimePerStage { get; private set; } = 1f;
        [field: Tooltip("강화 한 단계마다 늘어나는 줄의 수")]
        [field: SerializeField, Min(0)] public int RowsPerStage { get; private set; } = 1;
        [field: Tooltip("늘어난 줄 하나마다 피해가 늘어나는 비율")]
        [field: SerializeField, Min(0f)] public float DamagePerRow { get; private set; } = 0.08f;
        [field: Tooltip("재장전 시간을 끝까지 올렸을 때 다음 발을 쏠 수 있을 때까지의 시간(초)")]
        [field: SerializeField, Min(0f)] public float QuickInterval { get; private set; } = 0.12f;
        [field: Tooltip("탄 퍼짐 각도를 끝까지 올렸을 때의 부채꼴 각도")]
        [field: SerializeField, Range(0f, 180f)] public float WideFanAngle { get; private set; } = 90f;
        [field: Tooltip("가시 개수를 끝까지 올렸을 때 공중까지 닿는 세 줄이 뻗는 거리(m). 가까운 적을 조준해도 떠 있는 적까지 뻗는다")]
        [field: SerializeField, Min(0f)] public float SkyReach { get; private set; } = 18f;
        [field: Tooltip("가운데 줄과, 공중까지 닿는 세 줄의 폭(m)")]
        [field: SerializeField, Min(0f)] public float LaneWidth { get; private set; } = 2f;
        [field: Tooltip("가시당 피해를 끝까지 올렸을 때 가운데 가시가 커지는 배율. 이 줄에 맞으면 쉴드를 무시한다")]
        [field: SerializeField, Min(1f)] public float CenterScale { get; private set; } = 1.4f;
    }
}
