using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJM.Shop
{
    public enum ShopPage { Weapon, Stats, Items }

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

        /// <summary>무기를 고르는 단추. 무기 번호 순서다.</summary>
        public IReadOnlyList<Button> Tabs => tabs;

        public event Action<WeaponType> WeaponChanged;
        public event Action<UpgradeStat, float> Purchased;
        public WeaponType Weapon { get => weapon; set => SetWeapon(value); }
        IShop shop;
        WeaponProfile profile;

        [Header("상점 메뉴")]
        public Button[] pages;
        public Button reroll;
        public TMP_Text rollLabel;
        public Sprite playerIcon, itemIcon;
        [SerializeField, Tooltip("창 위쪽의 색 판")] Image header;
        [SerializeField, Tooltip("메뉴 순서(무기 강화, 기본 스탯, 아이템)로 위쪽 판의 그림")] Sprite[] headers;
        [SerializeField, Tooltip("메뉴 순서로 고른 메뉴 단추의 그림")] Sprite[] pageOn;
        public ShopPage Page { get; private set; }
        RunShop run;
        int hover = -1;

        void WirePages()
        {
            for (int i = 0; pages != null && i < pages.Length; i++)
            {
                var page = (ShopPage)i;
                pages[i].onClick.AddListener(() => { Deselect(); Show(page); });
            }
            if (reroll) reroll.onClick.AddListener(() =>
            {
                Deselect();
                if (Page == ShopPage.Items && run.Reroll()) Refresh();
            });
        }

        public void Show(ShopPage page)
        {
            if (profile == null || (page != ShopPage.Weapon && run == null)) return;
            Page = page;
            hover = -1;
            foreach (var button in tabs) button.gameObject.SetActive(page == ShopPage.Weapon);
            if (reroll) reroll.gameObject.SetActive(page == ShopPage.Items);
            for (int i = 0; pages != null && i < pages.Length; i++)
            {
                bool selected = i == (int)page;
                pages[i].image.sprite = selected ? pageOn[i] : tabOff;
                pages[i].GetComponentInChildren<TMP_Text>().color = selected ? Color.black : Color.white;
            }
            header.sprite = headers[(int)page];
            if (page == ShopPage.Weapon) ShowWeapon(profile);
            else
            {
                weaponName.text = page == ShopPage.Stats ? "기본 스탯" : "아이템";
                head.sprite = page == ShopPage.Stats ? playerIcon : itemIcon;
            }
            Refresh();
        }

        public void Hover(int index, bool enter)
        {
            if (Page != ShopPage.Items) return;
            if (enter) hover = index;
            else if (hover == index) hover = -1;
            Refresh();
        }

        void RenderPage()
        {
            if (Page == ShopPage.Items && reroll)
            {
                reroll.interactable = run.CanRoll;
                rollLabel.text = run.CanRoll ? $"{run.Price:N0} G" : $"<color=#FFB4A2>{run.Price:N0} G</color>";
            }
            for (int i = 0; i < rows.Length; i++)
            {
                if (Page == ShopPage.Stats) rows[i].RenderStat(run,i);
                else if (Page == ShopPage.Items)
                {
                    var item = run.Offer(i);
                    rows[i].RenderItem(item,run.Sold(i),item && run.Usable(item.effect),shop.Balance,hover == i);
                }
                else rows[i].Render(profile.rules[i],shop.Level(i),shop.CanBuy(i));
            }
        }

        void Awake()
        {
            WirePages();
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
            else if (Page != ShopPage.Weapon) Show(ShopPage.Weapon);
        }

        // Inspector changes bypass the property setter.
        void Update()
        {
            if (profile != null && profile.weapon != weapon) SetWeapon(weapon);
        }

        public void Bind(IShop shop, WeaponProfile profile, RunShop run = null)
        {
            this.run = run;
            this.shop = shop;
            this.profile = profile;
            weapon = profile.weapon;
            Show(ShopPage.Weapon);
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
            if (shop == null) return;
            if (Page == ShopPage.Items)
            {
                if (run.BuyItem(index)) Refresh();
                return;
            }
            if (Page == ShopPage.Stats)
            {
                if (run.BuyStat(index))
                {
                    Refresh();
                    rows[index].Celebrate(run.Level(index));
                }
                return;
            }
            if (!shop.TryBuy(index)) return;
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
            RenderPage();
        }
    }
}
