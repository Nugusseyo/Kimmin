using UnityEngine;
namespace JJM.Shop
{
    public sealed class ShopInstaller : MonoBehaviour
    {
        [SerializeField, Min(0)] int startingGold = 500;
        public ShopView view;
        public UpgradeRule[] rules = {
            new UpgradeRule("공격력", "", 10, 5, 150),
            new UpgradeRule("탄창 용량", "발", 18, 8, 100),
            new UpgradeRule("재장전 시간", "초", 1.4f, -.15f, 100),
            new UpgradeRule("초당 발사 수", "발", 7, 1, 150)
        };
        GoldWallet wallet;
        public UpgradeShop Shop { get; private set; }
        void Awake()
        {
            if (!view || view.rows.Length != rules.Length)
            {
                Debug.LogError("Each upgrade needs one UI row.", this);
                return;
            }
            wallet = new GoldWallet(startingGold);
            Shop = new UpgradeShop(wallet, rules);
            view.Bind(Shop, rules);
        }
        public void AddGold(int amount)
        {
            wallet.AddGold(amount);
            view.Refresh();
        }
    }
}
