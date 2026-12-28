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
        [InspectorName("스킬 즉시 충전 (+게이지)")] Energy,
        [InspectorName("통조림")] CannedFood = 10,
        [InspectorName("캣닢")] Catnip,
        [InspectorName("침 파편")] SpikeTrap,
        [InspectorName("부메랑")] Boomerang,
        [InspectorName("황금 폭탄")] GoldenBomb,
        [InspectorName("연인")] Partner,
        [InspectorName("동물 병원 주사기")] Syringe,
        [InspectorName("드릴")] Drill,
        [InspectorName("T팬티")] Elastic,
        [InspectorName("녹음기")] Recorder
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
        [Header("아이템 카드")]
        public string subtitle;
        [Min(0)] public float duration;
        [Min(0)] public int count;
        [Min(0)] public float radius;
        [Min(0)] public float secondary;

        public bool IsConsumable => (int)effect >= 10;
        public string Usage => effect switch
        {
            RunEffect.SpikeTrap or RunEffect.Boomerang or RunEffect.GoldenBomb or RunEffect.Drill => "투척 사용",
            RunEffect.Attack or RunEffect.Health or RunEffect.Defense or RunEffect.Charge => "이번 판 유지",
            _ => "즉시 사용"
        };
        public string Details => (description ?? "")
            .Replace("{amount}", amount.ToString("0.##"))
            .Replace("{duration}", duration.ToString("0.##"))
            .Replace("{count}", count.ToString())
            .Replace("{radius}", radius.ToString("0.##"))
            .Replace("{secondary}", secondary.ToString("0.##"));
        public string Summary => IsConsumable ? subtitle : RunShop.Label(effect) + " +" + amount.ToString("0.##") + RunShop.Unit(effect);
    }
}
