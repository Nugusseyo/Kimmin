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
        GoldWallet wallet;
        public UpgradeShop Shop => shops[view.Weapon];
        public event Action<WeaponType, UpgradeStat, float> Upgraded;

        void Awake()
        {
            wallet = new GoldWallet(startingGold);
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
            view.Bind(shops[weapon], profile);
        }

        void Notify(UpgradeStat stat, float value) => Upgraded?.Invoke(view.Weapon, stat, value);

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
