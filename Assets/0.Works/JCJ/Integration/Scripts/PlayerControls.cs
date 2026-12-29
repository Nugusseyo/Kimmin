using System;
using JYG.Weapons;
using Kimmin.Settings;
using Kimmin.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JCJ.Integration
{
    /// <summary>
    /// 설정 화면의 키와 감도를 따르는 조준과 발사. JYG의 Player 프리팹에 붙이고 WeaponInput은 끈다.
    /// 누르고 있으면 무기의 연사 속도로 쏘고(모아 쏘는 무기는 떼는 순간 쏜다), 시간이 멈춘 동안(설정, 상점, 결과)에는 쏘지 않는다.
    /// 엄폐 키를 누르고 있는 동안에는 바리케이드 뒤에 숨는다. 숨어서도 무기를 바꾸고 장전할 수 있지만 쏠 수는 없다.
    /// </summary>
    [RequireComponent(typeof(WeaponController), typeof(WeaponAim), typeof(UltimateSkill))]
    [RequireComponent(typeof(PlayerHealth), typeof(PlayerCover))]
    public sealed class PlayerControls : MonoBehaviour
    {
        private WeaponController weapons;
        private WeaponAim aim;
        private UltimateSkill ultimate;
        private PlayerHealth health;
        private PlayerCover cover;

        /// <summary>실제로 발사된 순간 발생. 탄약이 없어 장전만 할 때는 발생하지 않는다.</summary>
        public event Action<Weapon> Fired;
        /// <summary>장전 중이거나 탄약이 없어 쏠 수 없는데 발사 키를 누른 순간 발생.</summary>
        public event Action DryFired;
        /// <summary>숨을 바리케이드가 없는데 엄폐 키를 누른 순간 발생.</summary>
        public event Action CoverDenied;

        private void Awake()
        {
            weapons = GetComponent<WeaponController>();
            aim = GetComponent<WeaponAim>();
            ultimate = GetComponent<UltimateSkill>();
            health = GetComponent<PlayerHealth>();
            cover = GetComponent<PlayerCover>();
        }

        private void OnEnable()
        {
            GamePause.Set(false);
            weapons.WeaponFired += OnWeaponFired;
            cover.Denied += OnCoverDenied;
        }

        private void OnDisable()
        {
            weapons.WeaponFired -= OnWeaponFired;
            cover.Denied -= OnCoverDenied;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (GamePause.IsPaused || !health.IsAlive)
            {
                // 창이 열린 사이에 손을 떼면 닫을 때 저절로 나가므로 모으던 것을 버린다.
                weapons.CancelAttack();
                return;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            // 발사 전에 조준을 먼저 갱신해야 현재 방향으로 나간다.
            Aim();
            TakeCover();
            if (!weapons.CurrentWeapon) return;
            if (GameKeys.Swap.WasPressed) weapons.SwapStored();
            if (weapons.IsLowered)
            {
                if (weapons.CurrentWeapon.CurrentAmmo <= 0) weapons.Reload();
                return;
            }
            // 설정 화면에서 바꿀 수 있는 키 가운데 우클릭(조준)을 JYG가 정한 궁극기 키로 쓴다.
            if (GameKeys.Aim.WasPressed) ultimate.Execute();
            // 스스로 쏘는 궁극기(강아지)가 이어지는 동안에는 직접 쏘거나 장전하지 않는다.
            if (weapons.CurrentWeapon.IsAutoFiring) return;
            if (weapons.CurrentWeapon is IChargeWeapon charge) UseChargeWeapon(charge.ChargeRatio > 0f);
            else if (GameKeys.Fire.IsHeld) TryFire();
            else if (weapons.CurrentWeapon.CurrentAmmo <= 0) weapons.Reload();
        }

        // 누르고 있는 동안 숨는다. 숨을 수 없을 때 계속 누르고 있어도 한 번만 시도한다.
        private void TakeCover()
        {
            if (GameKeys.Cover.WasPressed) cover.Hide();
            else if (!GameKeys.Cover.IsHeld) cover.StandUp();
        }

        private void OnCoverDenied() => CoverDenied?.Invoke();

        // 직접 쏜 것은 TryFire가 알리므로, 스스로 쏜 것만 알린다.
        private void OnWeaponFired(Weapon weapon)
        {
            if (weapon.IsAutoFiring) Fired?.Invoke(weapon);
        }

        private void Aim()
        {
            var mouse = Mouse.current;
            var point = mouse != null ? mouse.position.ReadValue() : aim.ScreenPosition;
            point.x = Mathf.Clamp(point.x, 0f, Screen.width);
            point.y = Mathf.Clamp(point.y, 0f, Screen.height);
            aim.Aim(point);
        }

        // 누르는 동안의 Execute는 힘을 모으기만 하고, 떼는 순간의 Release가 쏜다.
        private void UseChargeWeapon(bool isCharging)
        {
            var weapon = weapons.CurrentWeapon;
            if (!GameKeys.Fire.IsHeld && isCharging)
            {
                weapons.Release();
                Fired?.Invoke(weapon);
            }
            else if (CanAttack(weapon) && GameKeys.Fire.IsHeld) weapons.Execute();
        }

        private void TryFire()
        {
            // 다 쓴 무기는 Execute 안에서 다음 무기로 바뀌므로 어느 무기였는지 먼저 기억한다.
            var weapon = weapons.CurrentWeapon;
            if (!CanAttack(weapon)) return;
            weapons.Execute();
            Fired?.Invoke(weapon);
        }

        // 발사 간격은 무기가 잰다. 캣닢과 폭주로 짧아진 간격도 무기만 안다.
        private bool CanAttack(Weapon weapon)
        {
            if (weapon.CanExecute) return true;
            if (weapon.CurrentAmmo <= 0) weapons.Reload();
            else if (weapon.IsCoolingDown) return false;
            // 누르고 있는 동안에는 되풀이하지 않는다.
            if (GameKeys.Fire.WasPressed) DryFired?.Invoke();
            return false;
        }
    }
}
