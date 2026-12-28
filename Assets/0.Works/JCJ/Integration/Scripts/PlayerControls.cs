using System;
using JYG.Weapons;
using Kimmin.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JCJ.Integration
{
    /// <summary>
    /// 설정 화면의 키와 감도를 따르는 조준과 발사. JYG의 WeaponInput 대신 붙인다.
    /// 누르고 있으면 무기의 연사 속도로 쏘고, 시간이 멈춘 동안(설정, 상점, 결과)에는 쏘지 않는다.
    /// </summary>
    [RequireComponent(typeof(WeaponController), typeof(WeaponAim), typeof(LaserSkill))]
    public sealed class PlayerControls : MonoBehaviour
    {
        [SerializeField] private WeaponUpgrades upgrades;
        [SerializeField] private DefenseHealth player;

        private WeaponController weapons;
        private WeaponAim aim;
        private LaserSkill laser;
        private Vector2 aimPosition;
        private float nextShotTime;

        /// <summary>실제로 발사된 순간 발생. 탄약이 없어 장전만 할 때는 발생하지 않는다.</summary>
        public event Action<Weapon> Fired;

        private void Awake()
        {
            weapons = GetComponent<WeaponController>();
            aim = GetComponent<WeaponAim>();
            laser = GetComponent<LaserSkill>();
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
            if (GamePause.IsPaused || !player.IsAlive) return;

            // 발사 전에 조준을 먼저 갱신해야 현재 방향으로 나간다.
            Aim();
            if (GameKeys.Swap.WasPressed) weapons.SwapStored();
            // 설정 화면에서 바꿀 수 있는 키 가운데 우클릭(조준)을 JYG가 정한 스킬 키로 쓴다.
            if (GameKeys.Aim.WasPressed) laser.Execute();
            if (GameKeys.Fire.IsHeld) TryFire();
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

        private void TryFire()
        {
            if (Time.time < nextShotTime) return;
            var weapon = weapons.CurrentWeapon;
            var fires = weapon.CanExecute;
            // 다 쓴 무기는 이 안에서 다음 무기로 바뀌므로 어느 무기였는지 먼저 기억한다.
            weapons.Execute();
            if (!fires) return;
            nextShotTime = Time.time + upgrades.TraitsOf(upgrades.NumberOf(weapon)).Interval;
            Fired?.Invoke(weapon);
        }
    }
}
