using UnityEngine;

namespace JCJ
{
    [CreateAssetMenu(menuName = "JCJ/Enemy Data")]
    public sealed class EnemyData : ScriptableObject
    {
        [field: Header("기본")]
        [field: SerializeField] public string DisplayName { get; internal set; } = "Enemy";
        [field: SerializeField, Min(1)] public float MaxHealth { get; internal set; } = 30f;
        [field: Tooltip("0이면 쉴드가 없다. 있으면 체력보다 먼저 깎이는 추가 피")]
        [field: SerializeField, Min(0)] public float MaxShield { get; internal set; }
        [field: Tooltip("쉴드가 남아 있는 동안 쉴드에 막히는 무기의 피해가 줄어드는 비율. 딱따구리, 벌, 스컹크는 줄어들지 않는다")]
        [field: SerializeField, Range(0, 0.9f)] public float ShieldReduction { get; internal set; }
        [field: SerializeField, Min(0)] public int Gold { get; internal set; } = 5;

        [field: Tooltip("켜면 머리 위 대신 화면 상단에 큰 체력바를 띄운다")]
        [field: SerializeField] public bool IsBoss { get; internal set; }

        [field: Header("이동")]
        [field: SerializeField, Min(0)] public float MoveSpeed { get; internal set; } = 4f;
        [field: Tooltip("같은 종류가 발맞춰 걷지 않게, 나올 때마다 이 비율 안에서 빨라지거나 느려진다")]
        [field: SerializeField, Range(0, 0.5f)] public float SpeedVariation { get; internal set; } = 0.1f;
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

        [field: Header("안내와 대사")]
        [field: Tooltip("처음 등장할 때 화면에 보여줄 대응법. 비우면 소개하지 않는다")]
        [field: SerializeField, TextArea] public string Tip { get; internal set; } = "";
        [field: Tooltip("공격하며 외치는 말. 이 중 하나를 고른다")]
        [field: SerializeField] public string[] Shouts { get; internal set; } = System.Array.Empty<string>();
        [field: Tooltip("쓰러지며 하는 말. 이 중 하나를 고른다")]
        [field: SerializeField] public string[] LastWords { get; internal set; } = System.Array.Empty<string>();
        [field: Tooltip("쓰러지며 하는 말의 목소리. 클립을 Last Words와 같은 순서로 넣는다. 보스의 목소리는 EnemySounds의 Boss Death에 넣는다")]
        [field: SerializeField] public SoundCue LastWordsVoice { get; internal set; } = new SoundCue();
    }
}
