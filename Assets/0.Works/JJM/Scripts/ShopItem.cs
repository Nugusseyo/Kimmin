using UnityEngine;

namespace JJM.Shop
{
    public enum RunEffect
    {
        [InspectorName("전체 공격력 (%)")] Attack,
        [InspectorName("최대 체력 (+HP)")] Health,
        [InspectorName("명중당 스킬 충전량 (%)")] Charge,
        [InspectorName("받는 피해 감소 (%)")] Defense,
        [InspectorName("체력 회복 (+HP)")] Heal,
        [InspectorName("스킬 즉시 충전 (+게이지)")] Energy
    }

    [CreateAssetMenu(menuName = "JJM/Shop Item", fileName = "NewShopItem")]
    public sealed class ShopItem : ScriptableObject
    {
        public string title = "새 아이템";
        [TextArea(2,5)] public string description;
        [Min(0)] public int price = 100;
        public RunEffect effect;
        [Min(.01f)] public float amount = 10;
        public Sprite icon;
        public bool available = true;
        public string Summary => RunShop.Label(effect) + " +" + amount.ToString("0.##") + RunShop.Unit(effect);
    }
}
