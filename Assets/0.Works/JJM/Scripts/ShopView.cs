using System;
using UnityEngine;
using UnityEngine.UI;

namespace JJM.Shop
{
    public enum ShopPage { Weapon, Stats, Items }

    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] WeaponType weapon;
        public Text gold, notice, weaponName, heading, rollLabel;
        public Button[] pages;
        public Button reroll;
        public Image[] icons;
        public Text[] durations;
        public UpgradeRow[] rows;
        public event Action<WeaponType> WeaponChanged;
        public event Action<UpgradeStat, float> Purchased;
        public WeaponType Weapon { get => weapon; set => SetWeapon(value); }
        public ShopPage Page { get; private set; }
        IShop shop;
        WeaponProfile profile;
        RunShop run;
        int hovered = -1;
        string message;

        void Awake()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].buy.onClick.AddListener(() => Purchase(index));
            }
            for (int i = 0; pages != null && i < pages.Length; i++)
            {
                var page = (ShopPage)i;
                pages[i].onClick.AddListener(() => Show(page));
            }
            if (reroll) reroll.onClick.AddListener(Roll);
        }

        public void SetWeapon(WeaponType value)
        {
            if (!Enum.IsDefined(typeof(WeaponType), value)) return;
            weapon = value;
            if (profile == null || profile.weapon != value) WeaponChanged?.Invoke(value);
            else if (Page != ShopPage.Weapon) Show(ShopPage.Weapon);
        }

        void Update()
        {
            if (profile != null && profile.weapon != weapon) SetWeapon(weapon);
        }

        public void Bind(IShop shop, WeaponProfile profile, RunShop run = null)
        {
            this.shop = shop;
            this.profile = profile;
            this.run = run;
            weapon = profile.weapon;
            Show(ShopPage.Weapon);
        }

        public void Show(ShopPage page)
        {
            if (profile == null || (page != ShopPage.Weapon && run == null)) return;
            Page = page;
            hovered = -1;
            foreach(var row in rows)
                if (row.TryGetComponent<ShopHighlight>(out var focus)) focus.meter?.ClearSparks();
            if (heading) heading.text = page == ShopPage.Items ? "아이템" : page == ShopPage.Stats ? "기본 스탯" : "장비 강화";
            if (weaponName) weaponName.text = page == ShopPage.Weapon ? profile.displayName : page == ShopPage.Stats ? "전체 무기 공통" : "";
            if (reroll) reroll.gameObject.SetActive(page == ShopPage.Items);
            for (int i=0; pages != null && i<pages.Length; i++)
                pages[i].GetComponent<Image>().color = (int)page == i ? new Color32(239,95,22,255) : new Color32(50,49,59,255);
            message = page switch {
                ShopPage.Items => "카드에 마우스를 올려 설명 확인   /   구매 즉시 적용 · 리롤 시 재입고",
                ShopPage.Stats => "이번 판에만 적용됩니다. 피해 감소는 최대 80%입니다.",
                _ => profile.displayName + " 강화 항목을 선택하세요."
            };
            Refresh();
        }

        void Roll()
        {
            if (Page != ShopPage.Items || !run.Reroll()) return;
            message = "새 상품 4개가 입고되었습니다.";
            Refresh();
        }

        public void Hover(int index, bool enter)
        {
            if(Page != ShopPage.Items) return;
            if(enter) hovered = index;
            else if(hovered == index) hovered = -1;
            Describe();
        }

        void Describe()
        {
            var item = hovered >= 0 && Page == ShopPage.Items ? run.Offer(hovered) : null;
            notice.text = item ? item.title + "  ·  " + (string.IsNullOrWhiteSpace(item.description) ? item.Summary : item.description) : message;
        }

        void Purchase(int index)
        {
            if (shop == null) return;
            if (Page == ShopPage.Items)
            {
                if (!run.BuyItem(index)) return;
                message = run.Offer(index).title + " 사용 완료";
                Refresh();
                return;
            }
            bool common = Page == ShopPage.Stats;
            if (!(common ? run.BuyStat(index) : shop.TryBuy(index))) return;
            var rule = common ? run.rules[index] : profile.rules[index];
            int level = common ? run.Level(index) : shop.Level(index);
            message = $"{rule.title} 강화 완료    Lv. {level}    -{rule.Price(level-1)} G";
            Refresh();
            if (rows[index].TryGetComponent<ShopHighlight>(out var focus)) focus.meter?.Celebrate(level);
            if (!common) Purchased?.Invoke(rule.stat, rule.Value(level));
        }

        public void Refresh()
        {
            if (shop == null) return;
            gold.text = shop.Balance.ToString("N0") + " G";
            if (Page == ShopPage.Items && reroll)
            {
                reroll.interactable = run.CanRoll;
                rollLabel.text = $"리롤  {run.Price:N0} G";
            }
            for(int i=0;i<rows.Length;i++)
            {
                var r = rows[i];
                var item = Page == ShopPage.Items ? run.Offer(i) : null;
                if(icons != null && icons.Length > i && icons[i])
                {
                    icons[i].sprite = item ? item.icon : null;
                    icons[i].enabled = icons[i].sprite != null;
                }
                if (durations != null && durations.Length > i && durations[i])
                {
                    durations[i].enabled = item != null;
                    if (item) durations[i].text = item.effect == RunEffect.Heal || item.effect == RunEffect.Energy ? "즉시 사용" : "이번 판 유지";
                }
                var meter = r.GetComponent<ShopHighlight>().meter;
                meter.enabled = Page != ShopPage.Items;
                if(Page == ShopPage.Weapon)
                    r.Render(profile.rules[i],shop.Level(i),shop.CanBuy(i));
                else if(Page == ShopPage.Stats)
                {
                    var rule = run.rules[i];
                    int lv = run.Level(i);
                    var effect = (RunEffect)i;
                    r.Render(rule,lv,run.Usable(effect) && shop.Balance >= rule.Price(lv));
                    float current = run.Total(effect);
                    float next = current + rule.increment;
                    if(effect == RunEffect.Defense) next = Mathf.Min(next,80);
                    r.stats.text = $"+{current:0.##}{rule.unit}" + (lv == rule.maxLevel || !run.Usable(effect) ? "" : $"   →   +{next:0.##}{rule.unit}");
                    if(!run.Usable(effect)) r.cost.text = "최대 강화";
                }
                else
                {
                    r.title.text = item ? item.title : "상품 없음";
                    r.stats.text = item ? item.Summary : "SO를 추가하세요";
                    r.level.text = !item ? "" : run.Sold(i) ? "품절" : "한정 1개";
                    bool usable = item && run.Usable(item.effect);
                    r.buy.interactable = usable && !run.Sold(i) && shop.Balance >= item.price;
                    r.cost.text = !item ? "-" : run.Sold(i) ? "품절" : !usable ? item.price + " G  사용 불가" :
                        item.price + (r.buy.interactable ? " G  구매" : " G  잔액 부족");
                }
            }
            Describe();
        }
    }
}
