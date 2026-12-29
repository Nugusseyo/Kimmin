using System.Collections.Generic;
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

        // 한 무기를 이만큼 강화할 때마다 그 무기의 궁극기가 한 단계 세진다.
        internal const int LevelsPerStage = 5;

        // 상점 항목을 끝까지 강화하면 그 무기의 궁극기에 붙는 효과.
        private static readonly Dictionary<(WeaponType, UpgradeStat), UltimatePerk> MaxedPerks = new Dictionary<(WeaponType, UpgradeStat), UltimatePerk>
        {
            { (WeaponType.DogCannon, UpgradeStat.Damage), UltimatePerk.BigDog },
            { (WeaponType.DogCannon, UpgradeStat.ReloadSeconds), UltimatePerk.ExtraVolleys },
            { (WeaponType.DogCannon, UpgradeStat.BlastRadius), UltimatePerk.ShieldErase },
            { (WeaponType.DogCannon, UpgradeStat.ProjectileSpeed), UltimatePerk.FastShells },

            { (WeaponType.CatRepeater, UpgradeStat.Damage), UltimatePerk.BigCat },
            { (WeaponType.CatRepeater, UpgradeStat.ShotsPerSecond), UltimatePerk.QuickCats },
            { (WeaponType.CatRepeater, UpgradeStat.Magazine), UltimatePerk.LongStay },
            { (WeaponType.CatRepeater, UpgradeStat.ReloadSeconds), UltimatePerk.GaugeRefund },

            { (WeaponType.Woodpecker, UpgradeStat.PeckDamage), UltimatePerk.ChiefBird },
            { (WeaponType.Woodpecker, UpgradeStat.AttachSeconds), UltimatePerk.BirdStorm },
            { (WeaponType.Woodpecker, UpgradeStat.PecksPerSecond), UltimatePerk.FastBirds },
            { (WeaponType.Woodpecker, UpgradeStat.ChainTargets), UltimatePerk.ClingingBirds },

            { (WeaponType.HedgehogShotgun, UpgradeStat.Damage), UltimatePerk.PiercingCenter },
            { (WeaponType.HedgehogShotgun, UpgradeStat.Pellets), UltimatePerk.SkySpikes },
            { (WeaponType.HedgehogShotgun, UpgradeStat.ReloadSeconds), UltimatePerk.QuickSpikes },
            { (WeaponType.HedgehogShotgun, UpgradeStat.SpreadDegrees), UltimatePerk.WideFan },

            { (WeaponType.BeeSniper, UpgradeStat.Damage), UltimatePerk.ToxicMist },
            { (WeaponType.BeeSniper, UpgradeStat.PierceCount), UltimatePerk.SwiftMist },
            { (WeaponType.BeeSniper, UpgradeStat.ChargeSeconds), UltimatePerk.LastingMist },
            { (WeaponType.BeeSniper, UpgradeStat.WeakPointPercent), UltimatePerk.ToxicSting },

            { (WeaponType.SkunkSprayer, UpgradeStat.DamagePerSecond), UltimatePerk.Execution },
            { (WeaponType.SkunkSprayer, UpgradeStat.SprayRadius), UltimatePerk.WideSpray },
            { (WeaponType.SkunkSprayer, UpgradeStat.GasSeconds), UltimatePerk.LongRampage },
            { (WeaponType.SkunkSprayer, UpgradeStat.SlowPercent), UltimatePerk.ShieldMelt }
        };

        [SerializeField] private ShopInstaller shop;
        [SerializeField] private WeaponController weapons;

        private ShotTraits[] traits;

        /// <summary>그 항목을 끝까지 강화했을 때 궁극기에 붙는 효과.</summary>
        internal static bool TryGetPerk(WeaponType weapon, UpgradeStat stat, out UltimatePerk perk) =>
            MaxedPerks.TryGetValue((weapon, stat), out perk);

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
            if (stat is UpgradeStat.Damage or UpgradeStat.PeckDamage or UpgradeStat.DamagePerSecond)
            {
                var rule = System.Array.Find(shop.Profile(type).rules, r => r.stat == stat);
                weapons.Weapons[number].AddFlat(
                    stat == UpgradeStat.DamagePerSecond ? WeaponStatType.PoisonDamage : WeaponStatType.Damage, rule.increment);
            }
            else Apply(number, stat, value);
            traits[number] = ReadTraits(number);
            UpdatePerks(type);
        }

        private void UpdatePerks(WeaponType type)
        {
            var rules = shop.Profile(type).rules;
            var total = 0;
            var maxed = new List<UltimatePerk>();
            for (var i = 0; i < rules.Length; i++)
            {
                var level = shop.Level(type, i);
                total += level;
                if (level >= rules[i].maxLevel && MaxedPerks.TryGetValue((type, rules[i].stat), out var perk)) maxed.Add(perk);
            }
            weapons.Weapons[(int)type].Perks.Set(total / LevelsPerStage, maxed);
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
