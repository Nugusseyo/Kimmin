using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JJM.Shop
{
    /// <summary>강화 항목 카드 한 장. 단계는 칸으로, 값은 "지금 ▶ 다음"으로 보여준다.</summary>
    public sealed class UpgradeRow : MonoBehaviour
    {
        public Button buy;
        public TMP_Text title;
        [SerializeField] TMP_Text now, next, price;
        [SerializeField] GameObject arrow, coin;
        [SerializeField] Image[] blocks;
        [SerializeField] Image plate;
        [SerializeField] Sprite blockOn, blockOff, plateOn, plateOff;
        [SerializeField] Color priceColor = Color.black, shortColor = Color.red, maxColor = Color.gray;

        [Header("아이템")]
        public TMP_Text itemSummary, itemDetail;
        public Image itemIcon;
        public Sprite defaultItemIcon;

        void ItemsVisible(bool show)
        {
            now.transform.parent.gameObject.SetActive(!show);
            if (itemSummary) itemSummary.gameObject.SetActive(show);
            if (itemDetail) itemDetail.gameObject.SetActive(show);
            if (itemIcon) itemIcon.gameObject.SetActive(show);
        }

        public void RenderStat(RunShop run, int index, int balance)
        {
            var effect = (RunEffect)index;
            var rule = run.rules[index];
            int level = run.Level(index);
            bool capped = !run.Usable(effect);
            Render(rule,level,!capped && balance >= rule.Price(level));
            float value = run.Total(effect);
            float after = value + rule.increment;
            if (effect == RunEffect.Defense) after = Mathf.Min(80,after);
            now.text = $"+{value:0.##}{rule.unit}";
            if (level < rule.maxLevel) next.text = $"+{after:0.##}{rule.unit}";
            if (capped)
            {
                arrow.SetActive(false);
                next.text = "";
                coin.SetActive(false);
                price.text = "최대";
                price.color = maxColor;
            }
        }

        public void RenderItem(ShopItem item, bool sold, bool usable, int balance, bool hover)
        {
            ItemsVisible(true);
            foreach (var block in blocks) block.gameObject.SetActive(false);
            title.text = item ? item.title : "상품 없음";
            bool active = item && !sold && usable && balance >= item.price;
            coin.SetActive(item && !sold);
            price.text = !item ? "-" : sold ? "품절" : item.price.ToString("N0");
            price.color = sold ? maxColor : active ? priceColor : shortColor;
            plate.sprite = active ? plateOn : plateOff;
            buy.interactable = active;
            if (!itemSummary) return;
            itemIcon.sprite = item && item.icon ? item.icon : defaultItemIcon;
            itemIcon.enabled = item && itemIcon.sprite;
            itemSummary.text = item ? item.Summary : "";
            itemDetail.text = !item ? "" : hover && !string.IsNullOrWhiteSpace(item.description)
                ? item.Details : sold ? "구매 완료" : !usable ? "사용 불가" : item.Usage;
        }

        public void Render(UpgradeRule rule, int current, bool available)
        {
            ItemsVisible(false);
            bool max = current >= rule.maxLevel;
            string Format(int n) => rule.Value(n).ToString("0.##") + rule.unit;

            title.text = rule.title;
            now.text = Format(current);
            next.text = max ? "" : Format(current + 1);
            arrow.SetActive(!max);

            for (int i = 0; i < blocks.Length; i++)
            {
                blocks[i].gameObject.SetActive(i < rule.maxLevel);
                blocks[i].sprite = i < current ? blockOn : blockOff;
            }

            coin.SetActive(!max);
            price.text = max ? "최대" : rule.Price(current).ToString("N0");
            price.color = max ? maxColor : available ? priceColor : shortColor;
            plate.sprite = available ? plateOn : plateOff;
            buy.interactable = available;
        }

        /// <summary>강화한 순간 새로 찬 칸과 값이 튄다. 상점은 시간이 멈춘 동안 열려 있다.</summary>
        public void Celebrate(int level)
        {
            if (level > 0 && level <= blocks.Length) Punch(blocks[level - 1].transform, .45f);
            Punch(now.transform, .2f);
        }

        static void Punch(Transform target, float strength)
        {
            target.DOKill(true);
            target.DOPunchScale(Vector3.one * strength, .28f, 7, .6f).SetUpdate(true).SetLink(target.gameObject);
        }
    }
}
