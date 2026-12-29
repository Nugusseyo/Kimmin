using System;
using System.Collections.Generic;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>
    /// 가진 아이템을 칸에 담아 둔다. 새 아이템은 앞의 빈칸부터 들어가고, 같은 아이템은 한 칸에 겹쳐 쌓인다.
    /// 다 쓴 칸은 비기만 할 뿐 뒤의 칸을 당겨 오지 않아, 누를 키가 도중에 바뀌지 않는다.
    /// </summary>
    public class ItemInventory : MonoBehaviour
    {
        [Tooltip("칸의 수. 칸마다 숫자키가 하나씩 있다")]
        [SerializeField, Min(1)] private int slotCount = 4;
        [Tooltip("시작할 때 가진 아이템. 같은 것을 여러 번 넣으면 겹쳐 쌓인다")]
        [SerializeField] private ItemDataSO[] startItems;

        private ItemSlot[] _slots;

        /// <summary>칸에 든 것이나 개수가 바뀌면 발생한다.</summary>
        public event Action Changed;

        public IReadOnlyList<ItemSlot> Slots => _slots;

        private void Awake()
        {
            _slots = new ItemSlot[slotCount];
            foreach (ItemDataSO item in startItems) Add(item);
        }

        /// <summary>담을 칸이 있는지. 칸이 모두 찼어도 이미 가진 아이템이면 더 담을 수 있다.</summary>
        public bool CanAdd(ItemDataSO item) => FindSlot(item) >= 0;

        /// <returns>담을 칸이 없어 담지 못했으면 false</returns>
        public bool Add(ItemDataSO item)
        {
            int index = FindSlot(item);
            if (index < 0) return false;

            _slots[index] = new ItemSlot(item, _slots[index].Count + 1);
            Changed?.Invoke();
            return true;
        }

        /// <summary>칸에서 하나를 꺼내 쓴다.</summary>
        public void Remove(int index)
        {
            if (_slots[index].IsEmpty) return;

            int count = _slots[index].Count - 1;
            _slots[index] = count > 0 ? new ItemSlot(_slots[index].Item, count) : default;
            Changed?.Invoke();
        }

        private int FindSlot(ItemDataSO item)
        {
            int index = Array.FindIndex(_slots, slot => slot.Item == item);
            return index >= 0 ? index : Array.FindIndex(_slots, slot => slot.IsEmpty);
        }
    }
}
