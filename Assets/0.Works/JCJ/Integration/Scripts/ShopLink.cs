using JJM.Shop;
using JYG.Weapons;
using Kimmin.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JCJ.Integration
{
    /// <summary>처치 골드를 상점 지갑과 HUD에 넣고, Tab으로 상점을 여닫는다.</summary>
    public sealed class ShopLink : MonoBehaviour
    {
        [SerializeField] private ShopInstaller shop;
        [SerializeField] private CombatHud hud;
        [SerializeField] private SettingsScreen settings;
        [SerializeField] private SurvivalDirector director;
        [SerializeField] private WeaponController weapons;
        [SerializeField] private WeaponUpgrades upgrades;
        [Tooltip("상점 옆에서 강화할 무기를 고르는 단추 묶음")]
        [SerializeField] private ShopWeaponTabs tabs;

        private bool isOpen;

        private void OnEnable()
        {
            EnemyEvents.Killed += OnKilled;
            shop.Upgraded += OnUpgraded;
            shop.BalanceChanged += ShowGold;
            director.Failed += OnFailed;
        }

        private void OnDisable()
        {
            EnemyEvents.Killed -= OnKilled;
            shop.Upgraded -= OnUpgraded;
            shop.BalanceChanged -= ShowGold;
            director.Failed -= OnFailed;
        }

        // 지갑은 상점의 Awake에서 만들어지므로 켜진 채로 시작했다가 여기서 끈다.
        private void Start()
        {
            shop.gameObject.SetActive(false);
            tabs.gameObject.SetActive(false);
            ShowGold();
        }

        private void Update()
        {
            // 상점의 닫기 단추는 팝업만 끄므로 여기서 뒤처리를 한다.
            if (isOpen && !shop.gameObject.activeSelf) Close();

            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame || settings.IsOpen) return;
            if (isOpen) Close();
            else if (director.State == SurvivalState.Running) Open();
        }

        internal void Open()
        {
            isOpen = true;
            tabs.Select((WeaponType)upgrades.NumberOf(weapons.CurrentWeapon));
            shop.gameObject.SetActive(true);
            tabs.gameObject.SetActive(true);
            GamePause.Set(true);
        }

        private void Close()
        {
            isOpen = false;
            shop.gameObject.SetActive(false);
            tabs.gameObject.SetActive(false);
            GamePause.Set(false);
        }

        // 쓰러지는 순간에 연 상점이 결과 화면을 막지 않게 한다.
        private void OnFailed()
        {
            if (isOpen) Close();
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            shop.AddGold(info.Gold);
            ShowGold();
        }

        private void OnUpgraded(WeaponType weapon, UpgradeStat stat, float value) => ShowGold();

        private void ShowGold() => hud.SetGold(shop.Shop.Balance);
    }
}
