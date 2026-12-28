using JJM.Shop;
using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 상점(JJM)의 수치를 무기(JYG)에 적용한다. 수치의 기준은 상점이다.
    /// WeaponController의 무기 순서가 곧 상점의 WeaponType이자 HUD의 무기 번호다.
    /// </summary>
    public sealed class WeaponUpgrades : MonoBehaviour
    {
        // 상점은 퍼지는 폭 전체를, 무기는 조준 방향에서 벗어나는 각도를 적는다. 멀리 있는 적도 맞도록 좁혀 쓴다.
        private const float SpreadRatio = 0.125f;

        [SerializeField] private ShopInstaller shop;
        [SerializeField] private WeaponController weapons;
        [Tooltip("무기 번호 순서의 발사 간격(초). 상점에 초당 발사 수나 충전 시간이 있으면 그 값을 쓴다")]
        [SerializeField] private float[] intervals = { 0.2f, 0.143f, 0.5f, 0.65f, 1.5f };

        private ShotTraits[] traits;

        internal ShotTraits TraitsOf(int weaponNumber) => traits[weaponNumber];

        internal int NumberOf(Weapon weapon)
        {
            for (var i = 0; i < weapons.Weapons.Count; i++)
                if (weapons.Weapons[i] == weapon) return i;
            return -1;
        }

        private void OnEnable() => shop.Upgraded += OnUpgraded;
        private void OnDisable() => shop.Upgraded -= OnUpgraded;

        private void Start()
        {
            var effects = new RunEffects(weapons);
            shop.Run.CanUse = effects.CanUse;
            shop.Run.Applied += effects.Apply;
            traits = new ShotTraits[weapons.Weapons.Count];
            for (var i = 0; i < traits.Length; i++)
            {
                foreach (var rule in shop.Profile((WeaponType)i).rules)
                    Apply(weapons.Weapons[i], rule.stat, Value(i, rule.stat, 0f));
                weapons.Weapons[i].Refill();
                traits[i] = ReadTraits(i);
            }
        }

        private void OnUpgraded(WeaponType type, UpgradeStat stat, float value)
        {
            var number = (int)type;
            if (number >= traits.Length) return;
            // Add the weapon-only delta so run-wide multipliers remain intact.
            if (stat == UpgradeStat.Damage || stat == UpgradeStat.PeckDamage)
            {
                var rule = System.Array.Find(shop.Profile(type).rules, r => r.stat == stat);
                weapons.Weapons[number].AddFlat(WeaponStatType.Damage, rule.increment);
            }
            else Apply(weapons.Weapons[number], stat, value);
            traits[number] = ReadTraits(number);
        }

        private static void Apply(Weapon weapon, UpgradeStat stat, float value)
        {
            switch (stat)
            {
                case UpgradeStat.Damage:
                case UpgradeStat.PeckDamage: Set(WeaponStatType.Damage, weapon.Damage); break;
                case UpgradeStat.Pellets: Set(WeaponStatType.ProjectileCount, weapon.ProjectileCount); break;
                case UpgradeStat.Magazine: Set(WeaponStatType.MagazineSize, weapon.MagazineSize); break;
                case UpgradeStat.ReloadSeconds: Set(WeaponStatType.ReloadTime, weapon.ReloadTime); break;
                case UpgradeStat.ProjectileSpeed: Set(WeaponStatType.ProjectileSpeed, weapon.ProjectileSpeed); break;
                case UpgradeStat.SpreadDegrees:
                    value *= SpreadRatio;
                    Set(WeaponStatType.SpreadAngle, weapon.SpreadAngle);
                    break;
            }

            void Set(WeaponStatType type, float current) => weapon.AddFlat(type, value - current);
        }

        private ShotTraits ReadTraits(int number)
        {
            var shotsPerSecond = Value(number, UpgradeStat.ShotsPerSecond, 1f / intervals[number]);
            return new ShotTraits(
                Value(number, UpgradeStat.ChargeSeconds, 1f / shotsPerSecond),
                Value(number, UpgradeStat.BlastRadius, 0f),
                Mathf.RoundToInt(Value(number, UpgradeStat.PierceCount, 0f)),
                Value(number, UpgradeStat.WeakPointPercent, 100f) / 100f - 1f,
                Value(number, UpgradeStat.AttachSeconds, 0f),
                1f / Value(number, UpgradeStat.PecksPerSecond, 1f),
                Mathf.RoundToInt(Value(number, UpgradeStat.ChainTargets, 0f)));
        }

        private float Value(int number, UpgradeStat stat, float fallback) =>
            shop.TryGetValue((WeaponType)number, stat, out var value) ? value : fallback;
    }
}
