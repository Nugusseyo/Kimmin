namespace JYG.Weapons
{
    public enum WeaponStatType
    {
        Damage,
        ProjectileCount,
        MagazineSize,
        ReloadTime,
        ProjectileSpeed,
        SpreadAngle,
        ReloadCount,
        GaugePerHit,
        FireInterval,
        PeckCount,
        PeckRate,
        ChargeTime,
        MinChargePower,
        MaxChargePower,
        PoisonDamage,
        PoisonDuration,
        SprayRange,
        ChainCount,
        BulletDamageRate,
        MaxChargeRatio
    }

    /// <summary>최종 값 = (기본값 + 고정 증가량) * 배율</summary>
    public class WeaponStat
    {
        private readonly float _baseValue;
        private float _flatBonus;
        private float _multiplier = 1f;

        public float Value => (_baseValue + _flatBonus) * _multiplier;

        public WeaponStat(float baseValue)
        {
            _baseValue = baseValue;
        }

        public void AddFlat(float amount) => _flatBonus += amount;

        /// <summary>0.2를 넣으면 +20%, -0.2를 넣으면 -20%. 여러 번 적용하면 합산된다.</summary>
        public void AddMultiplier(float amount) => _multiplier += amount;

        public void ResetModifiers()
        {
            _flatBonus = 0f;
            _multiplier = 1f;
        }
    }
}
