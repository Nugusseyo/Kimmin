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
    }
}
