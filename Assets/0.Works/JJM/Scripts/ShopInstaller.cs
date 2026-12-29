using System;
using System.Collections.Generic;
using UnityEngine;

namespace JJM.Shop
{
    public sealed class ShopInstaller : MonoBehaviour
    {
        [SerializeField, Min(0)] int startingGold = 500;
        public ShopView view;
        public WeaponProfile[] profiles = WeaponCatalog.Defaults();
        readonly Dictionary<WeaponType, UpgradeShop> shops = new();
        [SerializeField, Min(1)] int baseRerollPrice = 25;
        [Tooltip("새로고침할 때마다 다음 가격에 더하는 골드")]
        [SerializeField, Min(0)] int rerollPriceStep = 25;
        public UpgradeRule[] commonRules = {
            new UpgradeRule("전체 공격력","%",0,6,300) { priceStep = 150 },
            new UpgradeRule("최대 체력"," HP",0,15,150) { priceStep = 75 },
            new UpgradeRule("스킬 충전량","%",0,10,180) { priceStep = 90 },
            new UpgradeRule("피해 감소","%",0,4,220) { priceStep = 90 }
        };
        public RunShop Run { get; private set; }
        public event Action BalanceChanged;
        GoldWallet wallet;
        public UpgradeShop Shop => shops[view.Weapon];
        public event Action<WeaponType, UpgradeStat, float> Upgraded;
        /// <summary>지금 가진 골드로 살 수 있는 강화나 아이템이 하나라도 있는지.</summary>
        public bool HasAffordable
        {
            get
            {
                foreach (var shop in shops.Values)
                    if (shop.CanBuyAny) return true;
                return Run.CanBuyAny;
            }
        }

        void Awake()
        {
            wallet = new GoldWallet(startingGold);
            Run = new RunShop(wallet, Resources.LoadAll<ShopItem>("JJMShopItems"), baseRerollPrice, rerollPriceStep, commonRules);
            Run.Spent += () => BalanceChanged?.Invoke();
            Run.CanUse = effect => effect != RunEffect.Heal && effect != RunEffect.Energy;
            foreach (var profile in profiles)
            {
                if (profile.rules.Length != view.rows.Length || shops.ContainsKey(profile.weapon))
                    throw new InvalidOperationException("Check weapon IDs and upgrade row counts.");
                shops.Add(profile.weapon, new UpgradeShop(wallet, profile.rules));
            }
            view.WeaponChanged += Display;
            view.Purchased += Notify;
            Display(view.Weapon);
        }

        void OnDestroy()
        {
            if (!view) return;
            view.WeaponChanged -= Display;
            view.Purchased -= Notify;
        }

        public WeaponProfile Profile(WeaponType weapon) =>
            Array.Find(profiles, p => p.weapon == weapon);

        void Display(WeaponType weapon)
        {
            var profile = Profile(weapon);
            view.Bind(shops[weapon], profile, Run);
        }

        void Notify(UpgradeStat stat, float value) => Upgraded?.Invoke(view.Weapon, stat, value);

        /// <summary>index번째 항목을 강화한 횟수.</summary>
        public int Level(WeaponType weapon, int index) => shops[weapon].Level(index);

        public bool TryGetValue(WeaponType weapon, UpgradeStat stat, out float value)
        {
            value = 0;
            if (!shops.TryGetValue(weapon, out var shop)) return false;
            int index = Array.FindIndex(Profile(weapon).rules, rule => rule.stat == stat);
            if (index < 0) return false;
            value = shop.Value(index);
            return true;
        }

        public void AddGold(int amount)
        {
            wallet.AddGold(amount);
            view.Refresh();
        }
    }
}
