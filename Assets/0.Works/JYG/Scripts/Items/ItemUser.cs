using System;
using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>
    /// 칸에 든 아이템을 쓴다. 즉시 쓰는 아이템은 바로 쓰고, 던지는 아이템은 무기를 내려놓고 손에 들었다가 던진다.
    /// </summary>
    [RequireComponent(typeof(ItemInventory), typeof(WeaponController), typeof(WeaponAim))]
    [RequireComponent(typeof(PlayerHealth))]
    public class ItemUser : MonoBehaviour
    {
        private const int None = -1;

        [SerializeField] private ItemHand hand;
        [Tooltip("회복 파티클처럼 몸을 감싸는 효과가 나오는 곳. 무기 자리를 넣는다")]
        [SerializeField] private Transform effectPoint;
        [Tooltip("던진 뒤 무기를 다시 들 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float recoverTime = 0.25f;

        private ItemInventory _inventory;
        private WeaponAim _aim;
        private float _recoverEndTime;

        /// <summary>즉시 쓰는 아이템을 쓴 순간 발생한다.</summary>
        public event Action<InstantItemDataSO> Used;
        /// <summary>칸이 비었거나 지금 써도 소용이 없어 쓰지 못한 순간 발생한다. 누른 칸을 함께 넘긴다.</summary>
        public event Action<int> Denied;
        /// <summary>아이템을 손에 들거나, 던지거나, 내려놓은 순간 발생한다.</summary>
        public event Action HeldChanged;

        public PlayerHealth Health { get; private set; }
        public WeaponController Weapons { get; private set; }
        /// <summary>몸을 감싸는 효과가 나오는 위치.</summary>
        public Vector3 EffectPosition => effectPoint.position;
        /// <summary>던지려고 손에 든 칸. 들고 있지 않으면 -1이다.</summary>
        public int HeldSlot { get; private set; } = None;
        public bool IsHolding => HeldSlot != None;

        private void Awake()
        {
            _inventory = GetComponent<ItemInventory>();
            _aim = GetComponent<WeaponAim>();
            Health = GetComponent<PlayerHealth>();
            Weapons = GetComponent<WeaponController>();
        }

        private void Update()
        {
            if (Weapons.IsHolstered && !IsHolding && Time.time >= _recoverEndTime) DrawWeapon();
        }

        /// <summary>칸의 아이템을 쓰거나 손에 든다. 이미 손에 든 칸이면 내려놓는다.</summary>
        public void Select(int slot)
        {
            if (slot == HeldSlot)
            {
                PutAway();
                return;
            }

            switch (_inventory.Slots[slot].Item)
            {
                case InstantItemDataSO item when item.CanUse(this):
                    _inventory.Remove(slot);
                    item.Use(this);
                    Used?.Invoke(item);
                    break;

                case ThrownItemDataSO item:
                    Weapons.SetHolstered(true);
                    hand.Show(item.ModelPrefab);
                    SetHeldSlot(slot);
                    break;

                default:
                    Denied?.Invoke(slot);
                    break;
            }
        }

        /// <summary>손에 든 아이템을 조준한 곳으로 던진다.</summary>
        public void Throw()
        {
            if (!IsHolding) return;

            var item = (ThrownItemDataSO)_inventory.Slots[HeldSlot].Item;
            _inventory.Remove(HeldSlot);
            item.Throw(hand.ItemPosition, _aim);

            hand.Release();
            _recoverEndTime = Time.time + recoverTime;
            SetHeldSlot(None);
        }

        /// <summary>손에 든 아이템을 던지지 않고 내려놓는다. 아이템은 줄지 않는다.</summary>
        public void PutAway()
        {
            if (!IsHolding) return;

            DrawWeapon();
            SetHeldSlot(None);
        }

        private void DrawWeapon()
        {
            hand.Hide();
            Weapons.SetHolstered(false);
        }

        private void SetHeldSlot(int slot)
        {
            HeldSlot = slot;
            HeldChanged?.Invoke();
        }
    }
}
