using UnityEngine;
using UnityEngine.InputSystem;

namespace JYG.Items
{
    /// <summary>테스트용 임시 입력. I를 누르면 아이템을 차례로 하나씩 얻는다. 필요 없어지면 이 컴포넌트만 삭제한다.</summary>
    [RequireComponent(typeof(ItemInventory))]
    public class ItemTestInput : MonoBehaviour
    {
        [Tooltip("이 순서대로 얻는다. 담을 칸이 없는 것은 건너뛴다")]
        [SerializeField] private ItemDataSO[] items;

        private ItemInventory _inventory;
        private int _next;

        private void Awake()
        {
            _inventory = GetComponent<ItemInventory>();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame) AddNext();
        }

        private void AddNext()
        {
            for (int i = 0; i < items.Length; i++)
            {
                ItemDataSO item = items[_next];
                _next = (_next + 1) % items.Length;
                if (_inventory.Add(item)) return;
            }
        }
    }
}
