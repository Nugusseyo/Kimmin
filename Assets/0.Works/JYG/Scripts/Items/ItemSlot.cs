namespace JYG.Items
{
    /// <summary>아이템 한 칸에 든 것과 그 개수.</summary>
    public readonly struct ItemSlot
    {
        public readonly ItemDataSO Item;
        public readonly int Count;

        public bool IsEmpty => Count <= 0;

        public ItemSlot(ItemDataSO item, int count)
        {
            Item = item;
            Count = count;
        }
    }
}
