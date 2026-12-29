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
                    Apply(i, rule.stat, Value(i, rule.stat, 0f));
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
            else Apply(number, stat, value);
            traits[number] = ReadTraits(number);
        }

        private void Apply(int number, UpgradeStat stat, float value)
        {
            var weapon = weapons.Weapons[number];
            switch (stat)
            {
                case UpgradeStat.Damage:
                case UpgradeStat.PeckDamage: Set(WeaponStatType.Damage, value); break;
                case UpgradeStat.Pellets: Set(WeaponStatType.ProjectileCount, value); break;
                case UpgradeStat.Magazine: Set(WeaponStatType.MagazineSize, value); break;
                case UpgradeStat.ReloadSeconds: Set(WeaponStatType.ReloadTime, value); break;
                case UpgradeStat.ProjectileSpeed: Set(WeaponStatType.ProjectileSpeed, value); break;
                case UpgradeStat.SpreadDegrees: Set(WeaponStatType.SpreadAngle, value * SpreadRatio); break;
                case UpgradeStat.ShotsPerSecond: Set(WeaponStatType.FireInterval, 1f / value); break;
                case UpgradeStat.ChargeSeconds: Set(WeaponStatType.ChargeTime, value); break;
                case UpgradeStat.AttachSeconds:
                case UpgradeStat.PecksPerSecond:
                    var rate = Value(number, UpgradeStat.PecksPerSecond, 1f);
                    Set(WeaponStatType.PeckRate, rate);
                    Set(WeaponStatType.PeckCount, Value(number, UpgradeStat.AttachSeconds, 0f) * rate);
                    break;
                case UpgradeStat.ChainTargets: Set(WeaponStatType.ChainCount, value); break;
                case UpgradeStat.DamagePerSecond: Set(WeaponStatType.PoisonDamage, value); break;
                case UpgradeStat.GasSeconds: Set(WeaponStatType.PoisonDuration, value); break;
                // 상점은 가스가 끝에서 퍼지는 반경을, 무기는 퍼지는 각도를 쓴다.
                case UpgradeStat.SprayRadius:
                    Set(WeaponStatType.SpreadAngle, Mathf.Atan(value / weapon.GetStat(WeaponStatType.SprayRange)) * Mathf.Rad2Deg);
                    break;
            }

            void Set(WeaponStatType type, float target) => weapon.AddFlat(type, target - weapon.GetStat(type));
        }

        private ShotTraits ReadTraits(int number) => new ShotTraits(
            Value(number, UpgradeStat.BlastRadius, 0f),
            Mathf.RoundToInt(Value(number, UpgradeStat.PierceCount, 0f)),
            Value(number, UpgradeStat.WeakPointPercent, 100f) / 100f - 1f,
            Value(number, UpgradeStat.SlowPercent, 0f) / 100f,
            Value(number, UpgradeStat.GasSeconds, 0f));

        private float Value(int number, UpgradeStat stat, float fallback) =>
            shop.TryGetValue((WeaponType)number, stat, out var value) ? value : fallback;
    }
}
