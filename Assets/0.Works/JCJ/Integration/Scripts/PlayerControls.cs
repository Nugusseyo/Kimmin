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
    /// </summary>
    [RequireComponent(typeof(WeaponController), typeof(WeaponAim), typeof(UltimateSkill))]
    [RequireComponent(typeof(PlayerHealth))]
    public sealed class PlayerControls : MonoBehaviour
    {
        private WeaponController weapons;
        private WeaponAim aim;
        private UltimateSkill ultimate;
        private PlayerHealth health;

        /// <summary>실제로 발사된 순간 발생. 탄약이 없어 장전만 할 때는 발생하지 않는다.</summary>
        public event Action<Weapon> Fired;
        /// <summary>장전 중이거나 탄약이 없어 쏠 수 없는데 발사 키를 누른 순간 발생.</summary>
        public event Action DryFired;

        private void Awake()
        {
            weapons = GetComponent<WeaponController>();
            aim = GetComponent<WeaponAim>();
            ultimate = GetComponent<UltimateSkill>();
            health = GetComponent<PlayerHealth>();
        }

        private void OnEnable() => GamePause.Set(false);

        private void OnDisable()
        {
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
            if (!weapons.CurrentWeapon) return;
            if (GameKeys.Swap.WasPressed) weapons.SwapStored();
            // 설정 화면에서 바꿀 수 있는 키 가운데 우클릭(조준)을 JYG가 정한 궁극기 키로 쓴다.
            if (GameKeys.Aim.WasPressed) ultimate.Execute();
            if (weapons.CurrentWeapon is IChargeWeapon charge) UseChargeWeapon(charge.ChargeRatio > 0f);
            else if (GameKeys.Fire.IsHeld) TryFire();
            else if (weapons.CurrentWeapon.CurrentAmmo <= 0) weapons.Reload();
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
