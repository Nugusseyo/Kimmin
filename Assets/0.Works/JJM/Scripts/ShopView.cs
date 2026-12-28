using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJM.Shop
{
    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] WeaponType weapon;
        [SerializeField] TMP_Text gold, weaponName;
        public UpgradeRow[] rows;

        [Header("무기 고르기")]
        [SerializeField] Image head;
        [SerializeField, Tooltip("무기 번호 순서")] Sprite[] heads;
        [SerializeField, Tooltip("무기 번호 순서")] Button[] tabs;
        [SerializeField] Sprite tabOn, tabOff;
        [SerializeField, Min(1f)] float selectedScale = 1.16f;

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
            for (int i = 0; i < tabs.Length; i++)
            {
                var type = (WeaponType)i;
                tabs[i].onClick.AddListener(() =>
                {
                    Deselect();
                    SetWeapon(type);
                });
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
            this.shop = shop;
            this.profile = profile;
            weapon = profile.weapon;
            ShowWeapon(profile);
            Refresh();
        }

        /// <summary>고른 무기의 이름, 얼굴, 단추를 바꾼다.</summary>
        public void ShowWeapon(WeaponProfile profile)
        {
            weaponName.text = profile.displayName;
            int number = (int)profile.weapon;
            if (number < heads.Length) head.sprite = heads[number];
            for (int i = 0; i < tabs.Length; i++)
            {
                bool selected = i == number;
                tabs[i].image.sprite = selected ? tabOn : tabOff;
                tabs[i].transform.localScale = Vector3.one * (selected ? selectedScale : 1f);
            }
        }

        void Purchase(int index)
        {
            Deselect();
            if (shop == null || !shop.TryBuy(index)) return;
            var rule = profile.rules[index];
            int level = shop.Level(index);
            Refresh();
            rows[index].Celebrate(level);
            Purchased?.Invoke(rule.stat, rule.Value(level));
        }

        // 누른 단추가 선택된 채로 남으면 스페이스나 엔터에도 눌린다.
        static void Deselect()
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        public void Refresh()
        {
            if (shop == null) return;
            gold.text = shop.Balance.ToString("N0");
            for (int i = 0; i < rows.Length; i++)
                rows[i].Render(profile.rules[i], shop.Level(i), shop.CanBuy(i));
        }
    }
}
