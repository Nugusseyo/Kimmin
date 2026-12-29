using System;
using JJM.Shop;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>상점(JJM)에서 산 소모 아이템을 아이템 칸에 넣는다. 담을 칸이 없으면 사지 못하게 한다.</summary>
    // 구매 조건은 WeaponUpgrades(JCJ)가 Start에서 정하므로, 그 뒤에 실행해 조건을 덧붙인다.
    [DefaultExecutionOrder(100)]
    public class ItemShopLink : MonoBehaviour
    {
        [Serializable]
        private struct Goods
        {
            [Tooltip("상점 물품의 효과")]
            public RunEffect effect;
            [Tooltip("그 물품을 사면 받는 아이템")]
            public ItemDataSO item;
        }

        [SerializeField] private ShopInstaller shop;
        [SerializeField] private ItemInventory inventory;
        [Tooltip("여기에 없는 물품은 사도 아이템을 받지 않는다")]
        [SerializeField] private Goods[] goods;

        private void Start()
        {
            Func<RunEffect, bool> canUse = shop.Run.CanUse;
            shop.Run.CanUse = effect => canUse(effect) && HasRoom(effect);
            shop.Run.ItemPurchased += Give;
        }

        private void OnDestroy()
        {
            if (shop != null) shop.Run.ItemPurchased -= Give;
        }

        private bool HasRoom(RunEffect effect)
        {
            ItemDataSO item = FindItem(effect);
            return item == null || inventory.CanAdd(item);
        }

        private void Give(ShopItem bought)
        {
            ItemDataSO item = FindItem(bought.effect);
            if (item != null) inventory.Add(item);
        }

        private ItemDataSO FindItem(RunEffect effect) => Array.Find(goods, entry => entry.effect == effect).item;
    }
}
