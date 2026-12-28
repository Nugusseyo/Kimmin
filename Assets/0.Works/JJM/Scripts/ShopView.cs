using System;
using UnityEngine;
using UnityEngine.UI;

namespace JJM.Shop
{
    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] WeaponType weapon;
        public Text gold, notice, weaponName;
        public UpgradeRow[] rows;
        public event Action<WeaponType> WeaponChanged;
        public event Action<UpgradeStat, float> Purchased;
        public WeaponType Weapon { get => weapon; set => SetWeapon(value); }
        IShop shop;
        WeaponProfile profile;

        void Awake()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].buy.onClick.AddListener(() => Purchase(index));
            }
        }

        public void SetWeapon(WeaponType value)
        {
            if (!Enum.IsDefined(typeof(WeaponType), value)) return;
            weapon = value;
            if (profile == null || profile.weapon != value) WeaponChanged?.Invoke(value);
        }

        // Inspector changes bypass the property setter.
        void Update()
        {
            if (profile != null && profile.weapon != weapon) SetWeapon(weapon);
        }

        public void Bind(IShop shop, WeaponProfile profile)
        {
            foreach (var row in rows)
                if (row.TryGetComponent<ShopHighlight>(out var focus)) focus.meter?.ClearSparks();
            this.shop = shop;
            this.profile = profile;
            weapon = profile.weapon;
            if (weaponName) weaponName.text = profile.displayName;
            notice.text = profile.displayName + " 강화 항목을 선택하세요.";
            Refresh();
        }

        void Purchase(int index)
        {
            if (shop == null || !shop.TryBuy(index)) return;
            var rule = profile.rules[index];
            int level = shop.Level(index);
            notice.text = $"{profile.displayName}   /   {rule.title} 강화 완료    Lv. {level}    -{rule.Price(level-1)} G";
            Refresh();
            if (rows[index].TryGetComponent<ShopHighlight>(out var focus)) focus.meter?.Celebrate(level);
            Purchased?.Invoke(rule.stat, rule.Value(level));
        }

        public void Refresh()
        {
            if (shop == null) return;
            gold.text = shop.Balance.ToString("N0") + " G";
            for (int i = 0; i < rows.Length; i++)
                rows[i].Render(profile.rules[i], shop.Level(i), shop.CanBuy(i));
        }
    }
}

