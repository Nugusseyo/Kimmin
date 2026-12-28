using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>무기의 기본값. 런타임에는 읽기만 하고, 업그레이드는 Weapon의 WeaponStat에 적용한다.</summary>
    [CreateAssetMenu(fileName = "WeaponData", menuName = "JYG/Weapon Data")]
    public class WeaponDataSO : ScriptableObject
    {
        public const float MaxSpreadAngle = 45f;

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

        [field: Tooltip("탄퍼짐. 조준 방향에서 벗어날 수 있는 최대 각도(도). 0이면 퍼지지 않는다")]
        [field: SerializeField, Range(0f, MaxSpreadAngle)] public float SpreadAngle { get; private set; } = 2f;
        [field: Tooltip("투사체 하나가 적중할 때 차는 스킬 게이지")]
        [field: SerializeField, Min(0f)] public float GaugePerHit { get; private set; } = 2f;

        [field: Header("연사")]
        [field: Tooltip("켜면 공격 버튼을 누르고 있는 동안 계속 쏜다")]
        [field: SerializeField] public bool IsAutomatic { get; private set; }
        [field: Tooltip("1초에 쏠 수 있는 최대 횟수. 0이면 제한이 없다")]
        [field: SerializeField, Min(0f)] public float FireRate { get; private set; }

        [field: Header("연출")]
        [field: Tooltip("쏠 때 캐릭터가 받는 반동의 세기. 조준에는 영향이 없다")]
        [field: SerializeField, Min(0f)] public float Recoil { get; private set; } = 1f;
    }
}
