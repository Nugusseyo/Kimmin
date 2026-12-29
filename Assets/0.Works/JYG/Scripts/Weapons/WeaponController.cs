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
        [Tooltip("무기를 바꾸고 나서 쏠 수 있을 때까지의 시간(초). 발사 간격이 더 긴 무기는 발사 간격만큼 기다린다")]
        [SerializeField, Min(0f)] private float minSwapDelay = 0.3f;

        private readonly List<Weapon> _weapons = new();
        private readonly Queue<Weapon> _waitingWeapons = new();

        /// <summary>현재 무기나 보유 무기의 상태가 바뀌면 발생한다.</summary>
        public event Action Changed;
        /// <summary>보유한 무기의 공격이 적중할 때마다 발생한다.</summary>
        public event Action<Weapon> WeaponHit;
        /// <summary>보유한 무기에서 투사체가 나갈 때마다 발생한다.</summary>
        public event Action<Weapon> WeaponFired;
        /// <summary>보유한 무기가 장전을 시작할 때마다 발생한다. 보관한 무기가 스스로 장전할 때도 발생한다.</summary>
        public event Action<Weapon> WeaponReloadStarted;

        public IReadOnlyList<Weapon> Weapons => _weapons;
        public IReadOnlyCollection<Weapon> WaitingWeapons => _waitingWeapons;
        public Weapon CurrentWeapon { get; private set; }
        public Weapon StoredWeapon { get; private set; }
        /// <summary>무기를 내려놓은 상태. 그동안 무기는 보이지 않고 쏠 수도 없다.</summary>
        public bool IsHolstered { get; private set; }
        /// <summary>몸을 숨기느라 무기를 내린 상태. 무기는 보이지만 쏠 수 없고, 스스로 쏘는 궁극기도 멈춘다.</summary>
        public bool IsLowered { get; private set; }

        private void Awake()
        {
            foreach (WeaponDataSO data in weaponDatas)
            {
                if (data == null || data.WeaponPrefab == null)
                {
                    Debug.LogError($"{name}: 무기 데이터나 Weapon Prefab이 비어 있다.", this);
                    continue;
                }

                Weapon weapon = Instantiate(data.WeaponPrefab, weaponHolder);
                weapon.name = data.name;
                weapon.Init(data);
                weapon.gameObject.SetActive(false);
                weapon.Changed += () => Changed?.Invoke();
                weapon.Hit += hitWeapon => WeaponHit?.Invoke(hitWeapon);
                weapon.Fired += firedWeapon => WeaponFired?.Invoke(firedWeapon);
                weapon.ReloadStarted += reloadingWeapon => WeaponReloadStarted?.Invoke(reloadingWeapon);
                weapon.Depleted += Replace;
                _weapons.Add(weapon);
            }

            for (int i = 2; i < _weapons.Count; i++)
                _waitingWeapons.Enqueue(_weapons[i]);

            if (_weapons.Count > 1) StoredWeapon = _weapons[1];
            if (_weapons.Count > 0) Equip(_weapons[0]);
        }

        /// <summary>들고 있는 무기를 보관하고, 보관해 둔 무기를 꺼낸다. 총알을 쓴 무기는 보관된 동안 스스로 장전한다.</summary>
        public void SwapStored()
        {
            if (StoredWeapon == null) return;

            Weapon next = StoredWeapon;
            StoredWeapon = CurrentWeapon;
            Equip(next);

            // 총알이 남은 채로 꺼냈으면 장전을 기다리지 않고 바로 쏠 수 있어야 한다.
            if (next.CurrentAmmo > 0) next.CancelReload();
            StoredWeapon.Reload();
        }

        /// <summary>들고 있는 무기를 내려놓거나 다시 든다. 아이템을 손에 들 때 쓴다.</summary>
        public void SetHolstered(bool isHolstered)
        {
            if (IsHolstered == isHolstered) return;

            IsHolstered = isHolstered;
            if (CurrentWeapon != null) CurrentWeapon.gameObject.SetActive(!isHolstered);
        }

        /// <summary>무기를 내리거나 다시 겨눈다. 내리는 순간 모으던 힘은 버린다.</summary>
        public void SetLowered(bool isLowered)
        {
            if (IsLowered == isLowered) return;

            IsLowered = isLowered;
            if (isLowered) CancelAttack();
        }

        /// <summary>duration초 동안 보유한 모든 무기의 발사 간격을 interval초로 줄인다.</summary>
        public void BoostFireRate(float interval, float duration)
        {
            foreach (Weapon weapon in _weapons) weapon.BoostFireRate(interval, duration);
        }

        public void Execute()
        {
            if (CurrentWeapon == null || IsHolstered || IsLowered) return;

            CurrentWeapon.Execute();
            if (CurrentWeapon.IsDepleted) ReplaceDepletedWeapon();
        }

        /// <summary>공격 버튼을 뗐을 때 부른다. 모아 쏘는 무기는 이때 나간다.</summary>
        public void Release()
        {
            if (CurrentWeapon == null || IsHolstered || IsLowered) return;

            CurrentWeapon.Release();
            if (CurrentWeapon.IsDepleted) ReplaceDepletedWeapon();
        }

        public void CancelAttack()
        {
            if (CurrentWeapon != null) CurrentWeapon.CancelAttack();
        }

        public void Reload()
        {
            if (CurrentWeapon != null) CurrentWeapon.Reload();
        }

        // JCJ의 테스트가 이 이름으로 불러 다음 무기로 넘긴다.
        private void ReplaceDepletedWeapon() => Replace(CurrentWeapon);

        // 다 쓴 무기는 가득 채워 대기열 맨 뒤로 보내고, 그 자리를 대기열의 다음 무기로 채운다.
        private void Replace(Weapon depleted)
        {
            _waitingWeapons.Enqueue(depleted);
            Weapon next = _waitingWeapons.Dequeue();

            // 폭주하는 스컹크는 보관된 채로도 소모된다. 이때 들고 있는 무기는 그대로 둔다.
            if (depleted == StoredWeapon) StoredWeapon = next;
            else Equip(next);

            depleted.Refill();
        }

        private void Equip(Weapon weapon)
        {
            // 게임을 시작하며 드는 첫 무기는 기다리지 않는다.
            if (CurrentWeapon != null)
            {
                CurrentWeapon.gameObject.SetActive(false);
                weapon.DelayFire(minSwapDelay);
            }

            CurrentWeapon = weapon;
            CurrentWeapon.gameObject.SetActive(!IsHolstered);
            Changed?.Invoke();
        }
    }
}
