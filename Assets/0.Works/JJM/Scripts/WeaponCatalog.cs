using System;
using UnityEngine;

namespace JJM.Shop
{
    public enum WeaponType
    {
        [InspectorName("강아지 대포")] DogCannon = 0,
        [InspectorName("고양이 연발")] CatRepeater = 1,
        [InspectorName("딱따구리")] Woodpecker = 2,
        [InspectorName("고슴도치 샷건")] HedgehogShotgun = 3,
        [InspectorName("벌 스나이퍼")] BeeSniper = 4,
        [InspectorName("스컹크 방사형")] SkunkSprayer = 5
    }

    public enum UpgradeStat
    {
        Damage, BlastRadius, ReloadSeconds, ProjectileSpeed, Magazine, ShotsPerSecond,
        SpreadDegrees, PeckDamage, AttachSeconds, PecksPerSecond, ChainTargets,
        Pellets, PierceCount, ChargeSeconds, WeakPointPercent,
        DamagePerSecond, SprayRadius, GasSeconds, SlowPercent
    }

    [Serializable]
    public sealed class WeaponProfile
    {
        public WeaponType weapon;
        public string displayName;
        public UpgradeRule[] rules;
        public WeaponProfile(WeaponType weapon, string name, params UpgradeRule[] rules)
        {
            this.weapon = weapon;
            displayName = name;
            this.rules = rules;
        }
    }

    public static class WeaponCatalog
    {
        static UpgradeRule Rule(UpgradeStat stat, string title, string unit, float initial, float delta,
            int price = 100, int step = 40, int maxLevel = 5)
            => new UpgradeRule(title, unit, initial, delta, price) { stat = stat, priceStep = step, maxLevel = maxLevel };

        public static WeaponProfile[] Defaults() => new[] {
            new WeaponProfile(WeaponType.DogCannon, "강아지 대포",
                Rule(UpgradeStat.Damage,"폭발 피해","",255,58,140,60),
                Rule(UpgradeStat.BlastRadius,"폭발 반경","m",2.5f,.25f),
                Rule(UpgradeStat.ReloadSeconds,"재장전 시간","초",2.8f,-.26f),
                Rule(UpgradeStat.ProjectileSpeed,"포탄 속도","m/s",18,3)),
            new WeaponProfile(WeaponType.CatRepeater, "고양이 연발",
                Rule(UpgradeStat.Damage,"발당 피해","",30,7,140,60),
                Rule(UpgradeStat.Magazine,"탄창 용량","발",18,3),
                Rule(UpgradeStat.ReloadSeconds,"재장전 시간","초",1.4f,-.1f),
                Rule(UpgradeStat.ShotsPerSecond,"초당 발사 수","발",7,.5f,140,60)),
            new WeaponProfile(WeaponType.Woodpecker, "딱따구리",
                Rule(UpgradeStat.PeckDamage,"쪼기 피해","",9,2,140,60),
                Rule(UpgradeStat.AttachSeconds,"부착 시간","초",3,.2f),
                Rule(UpgradeStat.PecksPerSecond,"초당 쪼기","회",4,.3f),
                Rule(UpgradeStat.ChainTargets,"추가 전이 대상","명",1,1,250,150,2)),
            new WeaponProfile(WeaponType.HedgehogShotgun, "고슴도치 샷건",
                Rule(UpgradeStat.Damage,"가시당 피해","",24,3.5f,140,60),
                Rule(UpgradeStat.Pellets,"가시 개수","발",10,1,140,60),
                Rule(UpgradeStat.ReloadSeconds,"재장전 시간","초",2,-.16f),
                Rule(UpgradeStat.SpreadDegrees,"탄 퍼짐 각도","도",52,-3)),
            new WeaponProfile(WeaponType.BeeSniper, "벌 스나이퍼",
                Rule(UpgradeStat.Damage,"침 피해","",105,32,140,60),
                Rule(UpgradeStat.PierceCount,"추가 관통","명",1,1,200,100,3),
                Rule(UpgradeStat.ChargeSeconds,"충전 시간","초",1.5f,-.15f),
                Rule(UpgradeStat.WeakPointPercent,"약점 피해율","%",150,30)),
            new WeaponProfile(WeaponType.SkunkSprayer, "스컹크 방사형",
                Rule(UpgradeStat.DamagePerSecond,"초당 독 피해","",24,45,140,60),
                Rule(UpgradeStat.SprayRadius,"분사 반경","m",3,.35f),
                Rule(UpgradeStat.GasSeconds,"가스 지속 시간","초",2,.5f),
                Rule(UpgradeStat.SlowPercent,"둔화율","%",15,6))
        };
    }
}
