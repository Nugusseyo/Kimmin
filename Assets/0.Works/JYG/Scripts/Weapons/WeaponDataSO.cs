using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>무기의 기본값. 런타임에는 읽기만 하고, 업그레이드는 Weapon의 WeaponStat에 적용한다.</summary>
    [CreateAssetMenu(fileName = "WeaponData", menuName = "JYG/Weapon Data")]
    public class WeaponDataSO : ScriptableObject
    {
        public const float MaxSpreadAngle = 45f;
        /// <summary>발사 간격을 아무리 줄여도 이보다 빨라지지 않는다.</summary>
        public const float MinFireInterval = 0.02f;

        [field: Tooltip("UI에 표시할 무기 이름")]
        [field: SerializeField] public string DisplayName { get; private set; }

        [field: Header("Prefab")]
        [field: SerializeField] public Weapon WeaponPrefab { get; private set; }
        [field: Tooltip("투사체를 쏘지 않는 무기는 비워 둔다")]
        [field: SerializeField] public Projectile ProjectilePrefab { get; private set; }

        [field: Header("Stat")]
        [field: Tooltip("투사체 하나당 데미지")]
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 1f;
        [field: Tooltip("한 번 발사할 때 나가는 투사체 수")]
        [field: SerializeField, Min(1)] public int ProjectileCount { get; private set; } = 1;
        [field: Tooltip("탄창 크기. 한 번 발사할 때 1발을 쓴다")]
        [field: SerializeField, Min(1)] public int MagazineSize { get; private set; } = 10;
        [field: Tooltip("장전할 수 있는 횟수. 총알과 횟수를 모두 쓰면 다음 무기로 전환된다")]
        [field: SerializeField, Min(0)] public int ReloadCount { get; private set; } = 2;
        [field: SerializeField, Min(0f)] public float ReloadTime { get; private set; } = 1f;
        [field: SerializeField, Min(0f)] public float ProjectileSpeed { get; private set; } = 20f;

        [field: Tooltip("탄퍼짐. 조준 방향에서 벗어날 수 있는 최대 각도(도). 0이면 퍼지지 않는다. 화염방사기는 불길이 퍼지는 각도로 쓴다")]
        [field: SerializeField, Range(0f, MaxSpreadAngle)] public float SpreadAngle { get; private set; } = 2f;
        [field: Tooltip("투사체 하나가 적중할 때 차는 스킬 게이지")]
        [field: SerializeField, Min(0f)] public float GaugePerHit { get; private set; } = 2f;

        [field: Header("발사 간격")]
        [field: Tooltip("한 발 쏘고 다음 발을 쏠 수 있을 때까지의 시간(초). 그 전에는 연타해도 나가지 않는다")]
        [field: SerializeField, Min(MinFireInterval)] public float FireInterval { get; private set; } = 0.1f;
        [field: Tooltip("켜면 공격 버튼을 누르고 있는 동안 계속 쏜다. 누르고 있어야 힘이 모이는 스나이퍼도 켠다")]
        [field: SerializeField] public bool IsAutomatic { get; private set; }

        [field: Header("조준")]
        [field: Tooltip("오토에임 너비의 배수. 1이면 WeaponAim에 정한 너비 그대로고, 작을수록 조준점이 가리킨 적만 잡는다")]
        [field: SerializeField, Range(0f, 1f)] public float AutoAimScale { get; private set; } = 1f;

        [field: Header("쪼기")]
        [field: Tooltip("적에게 붙은 투사체가 쪼는 횟수. 쫄 때마다 Damage만큼 피해를 준다. 딱따구리만 쓴다")]
        [field: SerializeField, Min(1)] public int PeckCount { get; private set; } = 1;
        [field: Tooltip("1초에 쪼는 횟수")]
        [field: SerializeField, Min(0.1f)] public float PeckRate { get; private set; } = 8f;
        [field: Tooltip("붙는 순간 둘레의 다른 적에게 함께 날아가 쪼는 새의 수")]
        [field: SerializeField, Min(0)] public int ChainCount { get; private set; }

        [field: Header("차징 (스나이퍼만 쓴다)")]
        [field: Tooltip("100%까지 모으는 데 걸리는 시간(초)")]
        [field: SerializeField, Min(0f)] public float ChargeTime { get; private set; } = 1.5f;
        [field: Tooltip("누르자마자 뗐을 때의 위력. 0.5면 50%")]
        [field: SerializeField, Min(0f)] public float MinChargePower { get; private set; } = 0.5f;
        [field: Tooltip("100%까지 모았을 때의 위력. 2면 200%")]
        [field: SerializeField, Min(0f)] public float MaxChargePower { get; private set; } = 2f;
        [field: Tooltip("100%를 넘겨서 모을 수 있는 한도. 1.5면 150%까지 모으며, 걸리는 시간과 위력도 100%일 때의 1.5배가 된다")]
        [field: SerializeField, Min(1f)] public float MaxChargeRatio { get; private set; } = 1f;

        [field: Header("독 (스나이퍼와 화염방사기가 쓴다)")]
        [field: Tooltip("독 하나가 1초에 주는 피해. 스나이퍼는 맞힐 때마다 하나씩 쌓이고, 화염방사기는 하나만 걸려 시간이 되돌아간다")]
        [field: SerializeField, Min(0f)] public float PoisonDamage { get; private set; }
        [field: Tooltip("독이 이어지는 시간(초)")]
        [field: SerializeField, Min(0f)] public float PoisonDuration { get; private set; } = 3f;

        [field: Header("분사 (화염방사기만 쓴다)")]
        [field: Tooltip("불길이 닿는 거리(m)")]
        [field: SerializeField, Min(0f)] public float SprayRange { get; private set; } = 7f;
        [field: Tooltip("적이 쏜 탄환에 주는 피해의 배수. 5면 다섯 배")]
        [field: SerializeField, Min(0f)] public float BulletDamageRate { get; private set; } = 1f;

        [field: Header("연출")]
        [field: Tooltip("쏠 때 캐릭터가 받는 반동의 세기. 조준에는 영향이 없다")]
        [field: SerializeField, Min(0f)] public float Recoil { get; private set; } = 1f;
        [field: Tooltip("명중할 때 화면이 흔들리는 세기. 0이면 흔들리지 않고, 1이면 보스가 착지할 때만큼 흔들린다")]
        [field: SerializeField, Range(0f, 1f)] public float Shake { get; private set; }
    }
}
