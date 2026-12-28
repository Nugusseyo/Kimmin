using UnityEngine;

namespace JCJ
{
    [CreateAssetMenu(menuName = "JCJ/Enemy Data")]
    public sealed class EnemyData : ScriptableObject
    {
        [field: Header("기본")]
        [field: SerializeField] public string DisplayName { get; internal set; } = "Enemy";
        [field: SerializeField, Min(1)] public float MaxHealth { get; internal set; } = 30f;
        [field: SerializeField, Min(0)] public int Gold { get; internal set; } = 5;

        [field: Tooltip("켜면 머리 위 대신 화면 상단에 큰 체력바를 띄운다")]
        [field: SerializeField] public bool IsBoss { get; internal set; }

        [field: Header("이동")]
        [field: SerializeField, Min(0)] public float MoveSpeed { get; internal set; } = 4f;
        [field: SerializeField, Range(0, 1)] public float KnockbackResistance { get; internal set; }

        [field: Header("비행")]
        [field: Tooltip("0이면 땅에 서 있는다")]
        [field: SerializeField, Min(0)] public float HoverHeight { get; internal set; }
        [field: SerializeField, Min(0)] public float BobAmplitude { get; internal set; }
        [field: SerializeField, Min(0)] public float BobFrequency { get; internal set; } = 2f;
        [field: Tooltip("공격 위치에서 좌우로 오가는 폭(한쪽, m). 0이면 제자리")]
        [field: SerializeField, Min(0)] public float StrafeWidth { get; internal set; }
        [field: SerializeField, Min(0)] public float StrafeSpeed { get; internal set; } = 2f;

        [field: Header("공격")]
        [field: SerializeField, Min(0)] public float Damage { get; internal set; } = 5f;
        [field: Tooltip("플레이어로부터 멈춰 서는 거리")]
        [field: SerializeField, Min(1)] public float AttackRange { get; internal set; } = 4f;
        [field: Tooltip("때린 뒤 다음 예고까지 쉬는 시간. 보스는 BossController의 Rest Time을 쓴다")]
        [field: SerializeField, Min(0.1f)] public float AttackInterval { get; internal set; } = 1.5f;
        [field: Tooltip("예고 시작부터 실제로 맞을 때까지의 시간. EnemyView의 Attack Lead보다 길어야 한다")]
        [field: SerializeField, Min(0)] public float TelegraphTime { get; internal set; } = 0.4f;

        [field: Header("연출")]
        [field: SerializeField, Min(0)] public float SpawnDuration { get; internal set; } = 0.4f;
        [field: SerializeField, Min(0)] public float DeathDuration { get; internal set; } = 0.35f;
    }
}
