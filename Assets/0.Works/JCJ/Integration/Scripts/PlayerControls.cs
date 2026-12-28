using System;
using System.Collections.Generic;
using JYG.Weapons;
using Kimmin.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JCJ.Integration
{
    /// <summary>
    /// 설정 화면의 키와 감도를 따르는 조준과 발사. JYG의 Player 프리팹에 붙이고 WeaponInput은 끈다.
    /// 누르고 있으면 무기의 연사 속도로 쏘고(모아 쏘는 무기는 떼는 순간 쏜다), 시간이 멈춘 동안(설정, 상점, 결과)에는 쏘지 않는다.
    /// </summary>
    [RequireComponent(typeof(WeaponController), typeof(WeaponAim), typeof(LaserSkill))]
    [RequireComponent(typeof(PlayerHealth))]
    public sealed class PlayerControls : MonoBehaviour
    {
        [SerializeField] private WeaponUpgrades upgrades;

        private WeaponController weapons;
        private WeaponAim aim;
        private LaserSkill laser;
        private PlayerHealth health;
        private Vector2 aimPosition;
        // 무기마다 따로 센다. 느린 무기를 쏘고 바꿔 들어도 새 무기는 바로 나간다.
        private readonly Dictionary<Weapon, float> nextShotTimes = new Dictionary<Weapon, float>();

        /// <summary>실제로 발사된 순간 발생. 탄약이 없어 장전만 할 때는 발생하지 않는다.</summary>
        public event Action<Weapon> Fired;
        /// <summary>장전 중이거나 탄약이 없어 쏠 수 없는데 발사 키를 누른 순간 발생.</summary>
        public event Action DryFired;

        private void Awake()
        {
            weapons = GetComponent<WeaponController>();
            aim = GetComponent<WeaponAim>();
            laser = GetComponent<LaserSkill>();
            health = GetComponent<PlayerHealth>();
            aimPosition = new Vector2(Screen.width, Screen.height) * 0.5f;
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
                if (weapons.CurrentWeapon is ChargeGun charging) charging.CancelCharge();
                return;
            }

            // 발사 전에 조준을 먼저 갱신해야 현재 방향으로 나간다.
            Aim();
            if (GameKeys.Swap.WasPressed) weapons.SwapStored();
            // 설정 화면에서 바꿀 수 있는 키 가운데 우클릭(조준)을 JYG가 정한 스킬 키로 쓴다.
            if (GameKeys.Aim.WasPressed) laser.Execute();
            if (weapons.CurrentWeapon is ChargeGun chargeGun) UseChargeGun(chargeGun);
            else if (GameKeys.Fire.IsHeld) TryFire();
            else if (weapons.CurrentWeapon.CurrentAmmo <= 0) weapons.Reload();
        }

        private void Aim()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var move = mouse.delta.ReadValue() * GameSettings.MouseSensitivityScale;
                if (GameSettings.InvertY.IsOn) move.y = -move.y;
                aimPosition += move;
            }
            aimPosition.x = Mathf.Clamp(aimPosition.x, 0f, Screen.width);
            aimPosition.y = Mathf.Clamp(aimPosition.y, 0f, Screen.height);
            aim.Aim(aimPosition);
        }

        private void UseChargeGun(ChargeGun gun)
        {
            if (GameKeys.Fire.IsHeld)
            {
                if (IsResting(gun)) return;
                if (gun.CanExecute)
                {
                    gun.Charge(upgrades.TraitsOf(upgrades.NumberOf(gun)).Interval);
                    return;
                }
                if (GameKeys.Fire.WasPressed) DryFired?.Invoke();
            }
            else if (gun.ChargeRatio > 0f)
            {
                Fire(gun, gun.Recovery);
                return;
            }
            if (gun.CurrentAmmo <= 0) weapons.Reload();
        }

        private bool IsResting(Weapon weapon) =>
            nextShotTimes.TryGetValue(weapon, out var nextShotTime) && Time.time < nextShotTime;

        private void TryFire()
        {
            var weapon = weapons.CurrentWeapon;
            if (IsResting(weapon)) return;
            // 누르고 있는 동안에는 되풀이하지 않는다.
            if (!weapon.CanExecute && GameKeys.Fire.WasPressed) DryFired?.Invoke();
            Fire(weapon, upgrades.TraitsOf(upgrades.NumberOf(weapon)).Interval);
        }

        private void Fire(Weapon weapon, float rest)
        {
            var fires = weapon.CanExecute;
            // 다 쓴 무기는 이 안에서 다음 무기로 바뀌므로 어느 무기였는지 먼저 기억한다.
            weapons.Execute();
            if (!fires) return;
            nextShotTimes[weapon] = Time.time + rest;
            Fired?.Invoke(weapon);
        }
    }
}
