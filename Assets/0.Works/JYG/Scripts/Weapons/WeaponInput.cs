using UnityEngine;
using UnityEngine.InputSystem;

namespace JYG.Weapons
{
    /// <summary>Controls의 Player 액션(Aim, Swap, Attack, Skill)을 무기에 전달한다.</summary>
    [RequireComponent(typeof(WeaponController), typeof(WeaponAim), typeof(UltimateSkill))]
    public class WeaponInput : MonoBehaviour
    {
        private Controls _controls;
        private WeaponController _controller;
        private WeaponAim _aim;
        private UltimateSkill _ultimateSkill;
        private Vector2 _aimPosition;

        private void Awake()
        {
            _controls = new Controls();
            _controller = GetComponent<WeaponController>();
            _aim = GetComponent<WeaponAim>();
            _ultimateSkill = GetComponent<UltimateSkill>();
            _aimPosition = new Vector2(Screen.width, Screen.height) * 0.5f;
        }

        private void OnEnable()
        {
            _controls.Player.Enable();
            // Aim은 마우스 이동량이라 커서 위치와 어긋날 수 있으므로 커서를 잠근다.
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void OnDisable()
        {
            _controls.Player.Disable();
            _controller.CancelAttack();
            Cursor.lockState = CursorLockMode.None;
        }

        private void OnDestroy()
        {
            _controls.Dispose();
        }

        private void Update()
        {
            // 발사 전에 조준을 먼저 갱신해야 현재 조준 방향으로 나간다.
            UpdateAim();

            if (_controls.Player.Swap.WasPressedThisFrame()) _controller.SwapStored();
            if (IsAttacking()) _controller.Execute();
            if (_controls.Player.Attack.WasReleasedThisFrame()) _controller.Release();
            if (_controls.Player.Skill.WasPressedThisFrame()) _ultimateSkill.Execute();
        }

        // 연발 무기와 모아 쏘는 무기는 누르고 있는 동안, 나머지는 누른 순간에만 쏜다.
        private bool IsAttacking()
        {
            InputAction attack = _controls.Player.Attack;
            if (attack.WasPressedThisFrame()) return true;

            Weapon weapon = _controller.CurrentWeapon;
            return weapon != null && weapon.Data.IsAutomatic && attack.IsPressed();
        }

        /// <summary>이동량을 누적해 화면 안의 조준 좌표를 만든다.</summary>
        private void UpdateAim()
        {
            _aimPosition += _controls.Player.Aim.ReadValue<Vector2>();
            _aimPosition.x = Mathf.Clamp(_aimPosition.x, 0f, Screen.width);
            _aimPosition.y = Mathf.Clamp(_aimPosition.y, 0f, Screen.height);

            _aim.Aim(_aimPosition);
        }
    }
}
