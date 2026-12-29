using JJM.Shop;
using JYG.Weapons;
using Kimmin.Settings;
using Kimmin.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JCJ.Integration
{
    /// <summary>처치하거나 웨이브를 끝내서 번 골드를 상점 지갑과 HUD에 넣고, 설정의 상점 키로 상점을 여닫는다. Esc로도 닫는다.</summary>
    // 같은 Esc로 상점이 닫히고 설정이 열리지 않도록, 설정 화면이 Esc를 본 다음에 실행한다.
    [DefaultExecutionOrder(100)]
    public sealed class ShopLink : MonoBehaviour
    {
        [SerializeField] private ShopInstaller shop;
        [SerializeField] private CombatHud hud;
        [Tooltip("살 수 있는 상품이 있는 동안 상점 안내에 켜 두는 느낌표")]
        [SerializeField] private GameObject alert;
        [SerializeField] private SettingsScreen settings;
        [SerializeField] private SurvivalDirector director;
        [SerializeField] private WeaponController weapons;
        [SerializeField] private WeaponUpgrades upgrades;

        private bool isOpen;
        private bool wasInSettings;

        private void OnEnable()
        {
            EnemyEvents.Killed += OnKilled;
            shop.Upgraded += OnUpgraded;
            shop.BalanceChanged += ShowGold;
            director.WaveRewarded += AddGold;
            director.Failed += OnFailed;
        }

        private void OnDisable()
        {
            EnemyEvents.Killed -= OnKilled;
            shop.Upgraded -= OnUpgraded;
            shop.BalanceChanged -= ShowGold;
            director.WaveRewarded -= AddGold;
            director.Failed -= OnFailed;
        }

        // 지갑은 상점의 Awake에서 만들어지므로 켜진 채로 시작했다가 여기서 끈다.
        private void Start()
        {
            shop.gameObject.SetActive(false);
            ShowGold();
        }

        private void Update()
        {
            alert.SetActive(shop.HasAffordable);

            // 상점의 닫기 단추는 팝업만 끄므로 여기서 뒤처리를 한다.
            if (isOpen && !shop.gameObject.activeSelf) Close();

            // 상점 위에 띄운 설정을 Esc로 닫을 때 상점까지 닫지 않는다.
            var inSettings = settings.IsOpen || wasInSettings;
            wasInSettings = settings.IsOpen;
            if (inSettings) return;

            // 상점 키가 마우스 버튼이면 상점 안의 단추를 누를 때 닫히지 않게 한다.
            var toggle = GameKeys.Shop.WasPressed && !(isOpen && GameKeys.Shop.Path.StartsWith("<Mouse>"));
            var escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (isOpen && (toggle || escape)) Close();
            else if (toggle && director.State == SurvivalState.Running) Open();
        }

        internal void Open()
        {
            isOpen = true;
            settings.OpensWithEsc = false;
            shop.view.Weapon = (WeaponType)upgrades.NumberOf(weapons.CurrentWeapon);
            shop.gameObject.SetActive(true);
            GamePause.Set(true);
        }

        private void Close()
        {
            isOpen = false;
            settings.OpensWithEsc = true;
            shop.gameObject.SetActive(false);
            GamePause.Set(false);
        }

        // 쓰러지는 순간에 연 상점이 결과 화면을 막지 않게 한다.
        private void OnFailed()
        {
            if (isOpen) Close();
        }

        private void OnKilled(EnemyKilledInfo info) => AddGold(info.Gold);

        private void AddGold(int amount)
        {
            shop.AddGold(amount);
            ShowGold();
        }

        private void OnUpgraded(WeaponType weapon, UpgradeStat stat, float value) => ShowGold();

        private void ShowGold() => hud.SetGold(shop.Shop.Balance);
    }
}
