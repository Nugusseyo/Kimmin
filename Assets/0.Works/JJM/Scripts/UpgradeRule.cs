using UnityEngine;
namespace JJM.Shop
{
    [System.Serializable]
    public sealed class UpgradeRule
    {
        public UpgradeStat stat;
        public string title, unit;
        public float initial, increment;
        [Min(1)] public int maxLevel = 5;
        [Min(0)] public int basePrice, priceStep = 50;

        public UpgradeRule(string title, string unit, float initial, float increment, int price)
        {
            this.title = title;
            this.unit = unit;
            this.initial = initial;
            this.increment = increment;
            basePrice = price;
        }
        public float Value(int level) => initial + increment * level;
        public int Price(int level) => checked(basePrice + priceStep * level);
    }
}

