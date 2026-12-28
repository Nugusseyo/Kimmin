using UnityEngine;
using UnityEngine.UI;
namespace JJM.Shop
{
    public sealed class ShopView : MonoBehaviour
    {
        public Text gold, notice;
        public UpgradeRow[] rows;
        Font font;
        IShop shop;
        UpgradeRule[] rules;

        public void Bind(IShop shop, UpgradeRule[] rules)
        {
            this.shop = shop;
            this.rules = rules;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 24);
            if (font)
                foreach (var label in GetComponentsInChildren<Text>(true)) label.font = font;
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].buy.onClick.AddListener(() => Purchase(index));
            }
            Refresh();
        }
        void Purchase(int index)
        {
            if (shop.TryBuy(index))
                notice.text = $"{rules[index].title} 강화 완료    Lv. {shop.Level(index)}    /    -{rules[index].Price(shop.Level(index)-1)} G";
            Refresh();
        }
        public void Refresh()
        {
            gold.text = shop.Balance.ToString("N0") + " G";
            for (int i = 0; i < rows.Length; i++)
                rows[i].Render(rules[i], shop.Level(i), shop.CanBuy(i));
        }
        void OnDestroy() { if (font) Destroy(font); }
    }
}
