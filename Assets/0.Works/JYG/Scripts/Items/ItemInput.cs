using JYG.Weapons;
using Kimmin.Settings;
using Kimmin.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JYG.Items
{
    /// <summary>
    /// 숫자키로 칸의 아이템을 고르고, 발사 키로 손에 든 아이템을 던진다.
    /// 무기를 내려놓은 동안에는 설정(NKT)의 발사 키를 꺼서, 그 키로 쏘는 PlayerControls(JCJ)가 함께 쏘지 않게 한다.
    /// </summary>
    // 던지는 클릭으로 무기까지 나가지 않도록 무기 입력보다 먼저 실행한다.
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ItemUser))]
    public class ItemInput : MonoBehaviour
    {
        private ItemUser _user;
        private Controls _controls;
        private InputAction[] _slotActions;
        private InputAction _throwAction;
        private bool _isFireKeyTaken;

        private void Awake()
        {
            _user = GetComponent<ItemUser>();
            _controls = new Controls();
            _slotActions = new[] { _controls.Player.Item1, _controls.Player.Item2, _controls.Player.Item3, _controls.Player.Item4 };
            _throwAction = new InputAction("Throw", InputActionType.Button, GameKeys.Fire.Path);
        }

        private void OnEnable()
        {
            foreach (InputAction action in _slotActions) action.Enable();
        }

        private void OnDisable()
        {
            foreach (InputAction action in _slotActions) action.Disable();
            _user.PutAway();
            ReturnFireKey();
        }

        private void OnDestroy()
        {
            _controls.Dispose();
            _throwAction.Dispose();
        }

        private void Update()
        {
            // 설정, 상점, 결과 화면은 시간을 멈춘다. 그동안 누른 키로 아이템을 쓰면 안 된다.
            if (Time.timeScale == 0f) return;

            if (_user.Health.IsAlive) ReadKeys();
            else _user.PutAway();

            if (_user.Weapons.IsHolstered) TakeFireKey();
            else ReturnFireKey();
        }

        // PlayerControls(JCJ)는 상점에서 정한 발사 간격을 따로 재므로, 캣닢으로 줄어든 무기의 간격을 모른다.
        // 그래서 PlayerControls가 먼저 쏘게 두고, 쏘지 않은 프레임에 무기의 간격대로 이어 쏜다.
        // 모아 쏘는 무기는 버튼을 뗄 때 나가야 하므로 건너뛴다.
        private void LateUpdate()
        {
            if (Time.timeScale == 0f || !_user.Health.IsAlive) return;

            Weapon weapon = _user.Weapons.CurrentWeapon;
            if (weapon == null || !weapon.IsBoosted || weapon is IChargeWeapon) return;
            if (GameKeys.Fire.IsHeld) _user.Weapons.Execute();
        }

        private void ReadKeys()
        {
            for (int i = 0; i < _slotActions.Length; i++)
                if (_slotActions[i].WasPressedThisFrame()) _user.Select(i);

            if (_throwAction.WasPressedThisFrame()) _user.Throw();
        }

        private void TakeFireKey()
        {
            // 설정 화면은 닫힐 때 모든 키를 다시 켜므로 매 프레임 끈다.
            GameKeys.Fire.SetEnabled(false);
            if (_isFireKeyTaken) return;

            _isFireKeyTaken = true;
            _throwAction.ApplyBindingOverride(0, GameKeys.Fire.Path);
            _throwAction.Enable();
        }

        // 다시 켠 키는 새로 눌러야 눌린 것으로 치므로, 던진 버튼을 아직 떼지 않았어도 무기가 나가지 않는다.
        private void ReturnFireKey()
        {
            if (!_isFireKeyTaken) return;

            _isFireKeyTaken = false;
            _throwAction.Disable();
            GameKeys.Fire.SetEnabled(true);
        }
    }
}
