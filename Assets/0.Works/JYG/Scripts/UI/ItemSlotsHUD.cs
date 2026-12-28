using UnityEngine;

namespace JYG.Items
{
    /// <summary>가진 아이템을 칸마다 보여준다.</summary>
    public class ItemSlotsHUD : MonoBehaviour
    {
        [SerializeField] private ItemInventory inventory;
        [SerializeField] private ItemUser user;
        [Tooltip("숫자키 순서대로 넣는다")]
        [SerializeField] private ItemSlotView[] slots;

        private void OnEnable()
        {
            inventory.Changed += ShowItems;
            user.HeldChanged += ShowHeld;
            user.Denied += Deny;
        }

        private void Start()
        {
            ShowItems();
            ShowHeld();
        }

        private void OnDisable()
        {
            inventory.Changed -= ShowItems;
            user.HeldChanged -= ShowHeld;
            user.Denied -= Deny;
        }

        private void ShowItems()
        {
            for (int i = 0; i < slots.Length; i++) slots[i].Show(inventory.Slots[i]);
        }

        private void ShowHeld()
        {
            for (int i = 0; i < slots.Length; i++) slots[i].SetHeld(i == user.HeldSlot);
        }

        private void Deny(int slot)
        {
            slots[slot].Deny();
        }
    }
}
