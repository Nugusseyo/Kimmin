using System.Collections;
using System.Linq;
using JJM.Shop;
using JYG.Weapons;
using Kimmin.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace JCJ.Integration.Tests
{
    /// <summary>골드, 상점, HUD, 바리케이드, 승패와 다시 시작이 이어지는지 확인한다.</summary>
    public sealed class GameFlowTests : GameSession
    {
        private Mouse mouse;
        private InputSettings.BackgroundBehavior focus;
        private InputSettings.EditorInputBehaviorInPlayMode routing;

        [UnityTest]
        public IEnumerator Weapons_FollowShopOrderAndValues()
        {
            Assert.AreEqual(5, Weapons.Weapons.Count);
            Assert.AreEqual(Weapons.Weapons.Count, Object.FindAnyObjectByType<CombatHud>().WeaponCount, "HUD의 무기 수");
            for (var i = 0; i < Weapons.Weapons.Count; i++)
            {
                var weapon = Weapons.Weapons[i];
                var profile = Shop.Profile((WeaponType)i);
                Assert.AreEqual(profile.displayName, weapon.Data.DisplayName);
                foreach (var rule in profile.rules)
                    switch (rule.stat)
                    {
                        case UpgradeStat.Damage: Assert.AreEqual(rule.initial, weapon.Damage, 0.01f); break;
                        case UpgradeStat.Magazine: Assert.AreEqual(rule.initial, weapon.MagazineSize); break;
                        case UpgradeStat.Pellets: Assert.AreEqual(rule.initial, weapon.ProjectileCount); break;
                        case UpgradeStat.ReloadSeconds: Assert.AreEqual(rule.initial, weapon.ReloadTime, 0.01f); break;
                    }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Kill_PaysShop_AndUpgradeChangesWeapon()
        {
            var feed = Object.FindAnyObjectByType<CombatHud>().transform.Find("GoldPanel/Amount").GetComponent<TMP_Text>();
            var start = Shop.Shop.Balance;
            Assert.AreEqual(start.ToString("N0"), feed.text);

            var enemy = SpawnStill("Shooter", new Vector3(0f, 0f, 9f));
            yield return Ready(enemy);
            enemy.Health.TakeDamage(new DamageInfo(9999f));
            Assert.AreEqual(start + enemy.Data.Gold, Shop.Shop.Balance);
            Assert.AreEqual((start + enemy.Data.Gold).ToString("N0"), feed.text);

            var elite = Spawner.SpawnAt(LoadEnemy("Shooter"), new Vector3(0f, 0f, 9f),
                EnemyPower.Normal.AsElite(new EliteStats { health = 1f, damage = 1f, gold = 4f, scale = 1.3f }));
            yield return Ready(elite);
            elite.Health.TakeDamage(new DamageInfo(9999f));
            Assert.AreEqual(start + enemy.Data.Gold * 5, Shop.Shop.Balance, "정예는 네 배를 준다");

            var cat = Weapons.Weapons[(int)WeaponType.CatRepeater];
            var damage = cat.Damage;
            Buy(WeaponType.CatRepeater, UpgradeStat.Damage);
            Assert.AreEqual(damage + 5f, cat.Damage, 0.01f);
            Assert.AreEqual(Shop.Shop.Balance.ToString("N0"), feed.text);
            Assert.Less(Shop.Shop.Balance, start);
        }

        [UnityTest]
        public IEnumerator Melee_HitsBarricade_ThenPlayerOnceItBreaks()
        {
            Spawner.SpawnAt(LoadEnemy("Rusher"), new Vector3(0f, 0f, 9f));
            yield return Until(() => Barricade.Current < Barricade.Max, 6f);
            Assert.Less(Barricade.Current, Barricade.Max);
            Assert.AreEqual(Player.Max, Player.Current);

            Barricade.TakeDamage(new DamageInfo(99999f));
            yield return Until(() => Player.Current < Player.Max, 5f);
            Assert.Less(Player.Current, Player.Max);
        }

        [UnityTest]
        public IEnumerator DepletedWeapon_IsReplaced_AndHudFollows()
        {
            var first = Weapons.CurrentWeapon;
            var next = Weapons.WaitingWeapons.First();
            first.AddFlat(WeaponStatType.ReloadTime, -first.ReloadTime);
            yield return Until(() =>
            {
                Weapons.Execute();
                return Weapons.CurrentWeapon != first;
            }, 5f);
            Assert.AreEqual(next, Weapons.CurrentWeapon);

            yield return null;
            var shown = Object.FindAnyObjectByType<CombatHud>().transform.Find("WeaponPanel/Name").GetComponent<TMP_Text>();
            Assert.AreEqual(next.Data.DisplayName, shown.text);
            Weapons.SwapStored();
            yield return null;
            Assert.AreEqual(Weapons.CurrentWeapon.Data.DisplayName, shown.text);
        }

        [UnityTest]
        public IEnumerator Shop_StopsTime_UntilItsCloseButtonIsUsed()
        {
            var link = Object.FindAnyObjectByType<ShopLink>();
            Assert.IsFalse(Shop.gameObject.activeSelf);
            link.Open();
            Assert.IsTrue(Shop.gameObject.activeSelf);
            Assert.AreEqual(0f, Time.timeScale);

            Shop.transform.Find("Shop/Close").GetComponent<Button>().onClick.Invoke();
            yield return Until(() => Time.timeScale > 0f, 3f);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Shop.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Danger_IsShown_WithoutCoveringTheScreen()
        {
            var edge = Object.FindAnyObjectByType<HurtFlash>().GetComponent<CanvasGroup>();
            // 씬을 막 불러온 뒤의 긴 프레임이 지나가기를 기다린다.
            yield return Until(() => Time.unscaledDeltaTime < 0.05f, 3f);
            Player.TakeDamage(new DamageInfo(5f));
            var peak = 0f;
            yield return Until(() =>
            {
                peak = Mathf.Max(peak, edge.alpha);
                return false;
            }, 0.3f);
            Assert.That(peak, Is.InRange(0.1f, 0.5f), "살짝 맞으면 옅게 번쩍인다");
            yield return Until(() => edge.alpha <= 0f, 2f);
            Assert.AreEqual(0f, edge.alpha, "체력이 넉넉하면 남지 않는다");

            Player.TakeDamage(new DamageInfo(Player.Current - Player.Max * 0.3f));
            yield return Until(() => false, 1.5f);
            Assert.Greater(edge.alpha, 0.2f, "체력이 30% 이하면 붉은 기가 남는다");

            var notice = Barricade.transform.Find("BreakNotice/Plate").gameObject;
            Assert.IsFalse(notice.activeSelf);
            Barricade.TakeDamage(new DamageInfo(99999f));
            Assert.IsTrue(notice.activeSelf, "바리케이드가 부서지면 알린다");
            yield return Until(() => !notice.activeSelf, 5f);
            Assert.IsFalse(notice.activeSelf);
        }

        [UnityTest]
        public IEnumerator Trigger_WhileReloading_ClicksOncePerPress()
        {
            PlugMouse();
            var controls = Weapons.GetComponent<PlayerControls>();
            int shots = 0, clicks = 0;
            controls.Fired += _ => shots++;
            controls.DryFired += () => clicks++;
            controls.enabled = true;

            // 강아지 대포는 한 발을 쏘면 바로 장전한다.
            yield return Press(0.4f);
            Assert.AreEqual(1, shots);
            Assert.AreEqual(0, clicks, "쏘고 나서 누르고 있는 동안에는 딸깍거리지 않는다");
            Assert.IsTrue(Weapons.CurrentWeapon.IsReloading);
            yield return Press(0.2f);
            yield return Press(0.2f);
            Assert.AreEqual(1, shots);
            Assert.AreEqual(2, clicks);
        }

        // 에디터가 뒤에 있어도 입력이 게임에 들어가게 한다.
        private void PlugMouse()
        {
            var settings = InputSystem.settings;
            focus = settings.backgroundBehavior;
            routing = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mouse = InputSystem.AddDevice<Mouse>();
        }

        [TearDown]
        public void UnplugMouse()
        {
            if (mouse == null) return;
            InputSystem.RemoveDevice(mouse);
            mouse = null;
            InputSystem.settings.backgroundBehavior = focus;
            InputSystem.settings.editorInputBehaviorInPlayMode = routing;
        }

        private IEnumerator Press(float seconds)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            yield return Until(() => false, seconds);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Until(() => false, 0.1f);
        }

        [UnityTest]
        public IEnumerator Defeat_ShowsResult_AndRestartsClean()
        {
            Shop.AddGold(777);
            Director.enabled = true;
            Player.TakeDamage(new DamageInfo(99999f));
            // 쓰러지는 순간에 연 상점은 스스로 닫혀 결과 화면을 막지 않는다.
            Object.FindAnyObjectByType<ShopLink>().Open();
            yield return Until(() => Time.timeScale > 0f, 1f);
            Assert.IsFalse(Shop.gameObject.activeSelf);
            var result = Object.FindAnyObjectByType<ResultScreen>();
            yield return Until(() => Time.timeScale == 0f, 5f);
            Assert.AreEqual(SurvivalState.Failed, Director.State);
            Assert.AreEqual(0f, Time.timeScale);

            result.GetComponentInChildren<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            FindParts();
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(500, Shop.Shop.Balance);
            Assert.AreEqual(Player.Max, Player.Current);
            Assert.AreEqual(SurvivalState.Running, Director.State);
        }

        [UnityTest]
        public IEnumerator Survival_ClearsWithoutPayingForRemainingEnemies()
        {
            var config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<SurvivalConfig>(
                "Assets/0.Works/JCJ/Data/SurvivalConfig.asset"));
            Write(config, "<Duration>k__BackingField", 1f);
            Write(Director, "config", config);
            var cleared = 0;
            Director.Cleared += () => cleared++;
            var enemy = SpawnStill("Shooter", new Vector3(0f, 0f, 9f));
            Director.enabled = true;
            yield return Until(() => Time.timeScale == 0f, 8f);

            Assert.AreEqual(1, cleared);
            Assert.AreEqual(SurvivalState.Cleared, Director.State);
            Assert.IsFalse(enemy.IsAlive);
            Assert.AreEqual(500, Shop.Shop.Balance);
            Assert.AreEqual(0f, Time.timeScale, "결과 창이 뜨면 시간이 멈춘다");
        }
    }
}
