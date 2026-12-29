using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>고양이의 궁극기. 길고양이들이 와서 정해진 시간 동안 곁에서 함께 싸운다. 게이지를 많이 썼을수록 여러 마리가 온다.</summary>
    [CreateAssetMenu(fileName = "CatSquad", menuName = "JYG/Ultimate/Cat Squad")]
    public class CatSquadDataSO : UltimateDataSO
    {
        [field: Header("길고양이")]
        [field: SerializeField] public HelperCat CatPrefab { get; private set; }
        [field: Tooltip("털 무늬. 함께 있는 고양이끼리는 겹치지 않게 고른다")]
        [field: SerializeField] public Material[] Coats { get; private set; }
        [field: Tooltip("플레이어를 기준으로 고양이가 서는 자리(오른쪽, 위, 앞). 앞에 적은 자리부터 채운다. 게이지를 가득 채워 쓰면 모두 채운다")]
        [field: SerializeField] public Vector3[] Spots { get; private set; }
        [field: Tooltip("곁에 머무는 시간(초)")]
        [field: SerializeField, Min(0f)] public float Duration { get; private set; } = 15f;
        [field: Tooltip("한 마리가 쏘는 간격(초)")]
        [field: SerializeField, Min(0.1f)] public float FireInterval { get; private set; } = 1f;

        [field: Header("보스 약점과 투사체")]
        [field: Tooltip("보스의 열린 약점을 맞혔을 때 피해에 곱하는 배율. 다섯 마리면 유저가 노리지 않아도 약점이 닫히기 전에 부순다")]
        [field: SerializeField, Min(0f)] public float BossWeakPointRatio { get; private set; } = 3f;
        [field: Tooltip("날아오는 투사체를 맞혔을 때 피해에 곱하는 배율. 거대한 투사체는 여러 번 맞아야 떨어진다")]
        [field: SerializeField, Min(0f)] public float ProjectileRatio { get; private set; } = 10f;
        [field: Tooltip("이 거리(m) 안으로 들어온 투사체를 쏘아 떨어뜨린다")]
        [field: SerializeField, Min(0f)] public float ProjectileRange { get; private set; } = 12f;

        [field: Header("강화")]
        [field: Tooltip("강화 한 단계마다 더 머무는 시간(초)")]
        [field: SerializeField, Min(0f)] public float DurationPerStage { get; private set; } = 3f;
        [field: Tooltip("탄창 용량을 끝까지 올렸을 때 더 머무는 시간(초)")]
        [field: SerializeField, Min(0f)] public float LongStayTime { get; private set; } = 5f;
        [field: Tooltip("발당 피해를 끝까지 올렸을 때 한 마리가 커지는 배율")]
        [field: SerializeField, Min(1f)] public float BigCatScale { get; private set; } = 1.6f;
        [field: Tooltip("커진 고양이의 피해에 곱하는 배율")]
        [field: SerializeField, Min(1f)] public float BigCatDamage { get; private set; } = 2f;
        [field: Tooltip("초당 발사 수를 끝까지 올렸을 때 쏘는 간격에 곱하는 배율")]
        [field: SerializeField, Range(0.1f, 1f)] public float QuickInterval { get; private set; } = 0.85f;
        [field: Tooltip("재장전 시간을 끝까지 올렸을 때, 다섯 마리가 돌아가면 되돌려 받는 게이지의 비율. 적게 불렀으면 그만큼 줄어든다")]
        [field: SerializeField, Range(0f, 1f)] public float RefundRatio { get; private set; } = 0.1f;
    }
}
