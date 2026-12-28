using System;
using System.Collections.Generic;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 무기를 생성해 보관하고 사용한다. 들고 있는 무기, 보관한 무기, 대기열로 나뉜다.
    /// 스왑은 들고 있는 무기와 보관한 무기를 맞바꾸고, 다 쓴 무기는 대기열의 다음 무기로 교체된다.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private Transform weaponHolder;
        [Tooltip("첫 번째는 들고 시작하고, 두 번째는 보관, 나머지는 대기열에 순서대로 들어간다")]
        [SerializeField] private WeaponDataSO[] weaponDatas;

        private readonly List<Weapon> _weapons = new();
        private readonly Queue<Weapon> _waitingWeapons = new();

        /// <summary>현재 무기나 보유 무기의 상태가 바뀌면 발생한다.</summary>
        public event Action Changed;

        public IReadOnlyList<Weapon> Weapons => _weapons;
        public IReadOnlyCollection<Weapon> WaitingWeapons => _waitingWeapons;
        public Weapon CurrentWeapon { get; private set; }
        public Weapon StoredWeapon { get; private set; }

        private void Awake()
        {
            foreach (WeaponDataSO data in weaponDatas)
            {
                Weapon weapon = Instantiate(data.WeaponPrefab, weaponHolder);
                weapon.name = data.name;
                weapon.Init(data);
                weapon.gameObject.SetActive(false);
                weapon.Changed += () => Changed?.Invoke();
                _weapons.Add(weapon);
            }

            for (int i = 2; i < _weapons.Count; i++)
                _waitingWeapons.Enqueue(_weapons[i]);

            if (_weapons.Count > 1) StoredWeapon = _weapons[1];
            if (_weapons.Count > 0) Equip(_weapons[0]);
        }

        /// <summary>들고 있는 무기를 총알과 장전 횟수 그대로 보관하고, 보관해 둔 무기를 꺼낸다.</summary>
        public void SwapStored()
        {
            if (StoredWeapon == null) return;

            Weapon next = StoredWeapon;
            StoredWeapon = CurrentWeapon;
            Equip(next);
        }

        public void Execute()
        {
            if (CurrentWeapon == null) return;

            CurrentWeapon.Execute();

            if (CurrentWeapon.IsDepleted)
                ReplaceDepletedWeapon();
        }

        public void Reload()
        {
            if (CurrentWeapon != null) CurrentWeapon.Reload();
        }

        // 다 쓴 무기는 가득 채워 대기열 맨 뒤로 보내고, 대기열의 다음 무기를 든다. 보관한 무기는 그대로 둔다.
        private void ReplaceDepletedWeapon()
        {
            Weapon depleted = CurrentWeapon;
            _waitingWeapons.Enqueue(depleted);
            Equip(_waitingWeapons.Dequeue());
            depleted.Refill();
        }

        private void Equip(Weapon weapon)
        {
            if (CurrentWeapon != null)
                CurrentWeapon.gameObject.SetActive(false);

            CurrentWeapon = weapon;
            CurrentWeapon.gameObject.SetActive(true);
            Changed?.Invoke();
        }
    }
}
