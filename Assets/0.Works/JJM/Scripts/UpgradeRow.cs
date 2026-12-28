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

        public void Render(UpgradeRule rule, int current, bool available)
        {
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
