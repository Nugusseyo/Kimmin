using UnityEngine;
using UnityEngine.UI;
namespace JJM.Shop
{
    public sealed class UpgradeRow : MonoBehaviour
    {
        public Text title, level, stats, cost;
        public Button buy;

        public void Render(UpgradeRule rule, int current, bool available)
        {
            bool max = current >= rule.maxLevel;
            if (TryGetComponent<ShopHighlight>(out var focus) && focus.meter)
            {
                focus.meter.steps = rule.maxLevel;
                focus.meter.filled = current;
                focus.meter.SetVerticesDirty();
            }
            title.text = rule.title;
            level.color = Color.white;
            level.text = $"Lv. {current}/{rule.maxLevel}";
            string Format(int n) => rule.Value(n).ToString("0.##") + rule.unit;
            stats.text = max ? Format(current) : $"{Format(current)}    →    {Format(current + 1)}";
            cost.text = max ? "최대 강화" : rule.Price(current) + (available ? " G   강화" : " G   잔액 부족");
            buy.interactable = available;
        }
    }
}

