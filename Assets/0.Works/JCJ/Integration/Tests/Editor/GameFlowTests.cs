using System.Collections;
using System.Linq;
using JJM.Shop;
using JYG.Items;
using JYG.Weapons;
using Kimmin.Settings;
using Kimmin.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace JCJ.Integration.Tests
{
    /// <summary>골드, 상점, HUD, 바리케이드, 승패와 다시 시작이 이어지는지 확인한다.</summary>
    public sealed class GameFlowTests : GameSession
    {
        private Mouse mouse;
        private Keyboard keyboard;
        private InputSettings.BackgroundBehavior focus;
        private InputSettings.EditorInputBehaviorInPlayMode routing;

        [UnityTest]
        public IEnumerator Weapons_FollowShopOrderAndValues()
        {
            Assert.AreEqual(6, Weapons.Weapons.Count);
            Assert.GreaterOrEqual(Object.FindAnyObjectByType<CombatHud>().WeaponCount, Weapons.Weapons.Count, "HUD에 모든 무기의 모습이 있다");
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
            Assert.AreEqual(start.ToString("N0"), feed.text, "아이콘이 닿기 전에는 숫자가 오르지 않는다");
            yield return Until(() => feed.text == (start + enemy.Data.Gold).ToString("N0"), 3f);
            Assert.AreEqual((start + enemy.Data.Gold).ToString("N0"), feed.text);

            var elite = Spawner.SpawnAt(LoadEnemy("Shooter"), new Vector3(0f, 0f, 9f),
                EnemyPower.Normal.AsElite(new EliteStats { health = 1f, damage = 1f, gold = 4f, scale = 1.3f }));
            yield return Ready(elite);
            elite.Health.TakeDamage(new DamageInfo(9999f));
            Assert.AreEqual(start + enemy.Data.Gold * 5, Shop.Shop.Balance, "정예는 네 배를 준다");

            var cat = Weapons.Weapons[(int)WeaponType.CatRepeater];
            var damage = cat.Damage;
            Buy(WeaponType.CatRepeater, UpgradeStat.Damage);
            Assert.AreEqual(damage + Shop.Profile(WeaponType.CatRepeater).rules[0].increment, cat.Damage, 0.01f);
            yield return Until(() => feed.text == Shop.Shop.Balance.ToString("N0"), 3f);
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
        public IEnumerator Cover_BarricadeTakesHits_WhileKeyIsHeld()
        {
            RouteInput();
            keyboard = InputSystem.AddDevice<Keyboard>();
            var cover = Weapons.GetComponent<PlayerCover>();
            var controls = Weapons.GetComponent<PlayerControls>();
            var denied = 0;
            controls.CoverDenied += () => denied++;
            controls.enabled = true;
            var hint = GameObject.Find("CoverHint").GetComponent<CanvasGroup>();
            var key = hint.transform.Find("Key").GetComponent<UnityEngine.UI.Image>();
            var idle = key.color;

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(KeyOf(GameKeys.Cover)));
            yield return Until(() => cover.Amount >= 1f, 1f);
            Assert.IsTrue(cover.IsHiding, "누르고 있는 동안 숨는다");
            yield return Until(() => key.color != idle, 1f);
            Assert.AreNotEqual(idle, key.color, "숨는 동안 HUD의 엄폐 키가 켜진다");
            var before = Barricade.Current;
            Player.TakeDamage(new DamageInfo(10f));
            Assert.AreEqual(Player.Max, Player.Current);
            Assert.AreEqual(before - 10f, Barricade.Current, 0.01f, "바리케이드가 대신 맞는다");
            var ammo = Weapons.CurrentWeapon.CurrentAmmo;
            Weapons.Execute();
            Assert.AreEqual(ammo, Weapons.CurrentWeapon.CurrentAmmo, "숨은 동안에는 쏘지 않는다");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Until(() => cover.Amount <= 0f, 1f);
            Assert.IsFalse(cover.IsHiding, "떼면 일어난다");
            Player.TakeDamage(new DamageInfo(10f));
            Assert.AreEqual(Player.Max - 10f, Player.Current, 0.01f);

            Barricade.TakeDamage(new DamageInfo(99999f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(KeyOf(GameKeys.Cover)));
            yield return Until(() => denied > 0, 1f);
            Assert.AreEqual(1, denied);
            Assert.IsFalse(cover.IsHiding, "바리케이드가 없으면 숨을 수 없다");
            yield return Until(() => hint.alpha < 1f, 1f);
            Assert.Less(hint.alpha, 1f, "숨을 수 없으면 엄폐 안내가 흐려진다");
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
        public IEnumerator Hud_ShowsDamage_AndWaveNumberComesBack()
        {
            var hud = Object.FindAnyObjectByType<CombatHud>();
            var damage = hud.transform.Find("PlayerPanel/Damage0").GetComponent<TMP_Text>();
            Assert.IsFalse(damage.gameObject.activeSelf);
            Player.TakeDamage(new DamageInfo(5f));
            Assert.IsTrue(damage.gameObject.activeSelf);
            Assert.AreEqual("-5", damage.text);
            yield return Until(() => !damage.gameObject.activeSelf, 3f);
            Assert.IsFalse(damage.gameObject.activeSelf, "잠깐 떴다가 사라진다");

            var number = (RectTransform)hud.transform.Find("Wave/Number");
            var boss = hud.transform.Find("BossEntrance").gameObject;
            yield return Until(() => number.localScale.x <= 1f, 3f);
            var home = number.anchoredPosition;
            hud.SetWave(7);
            yield return Until(() => number.localScale.x > 1.5f, 2f);
            Assert.AreNotEqual(home, number.anchoredPosition);
            hud.ShowBoss();
            Assert.AreEqual("7", number.GetComponent<TMP_Text>().text, "도중에 끊겨도 바뀐 숫자가 남는다");
            Assert.AreEqual(home, number.anchoredPosition);
            Assert.IsTrue(boss.activeSelf);
            yield return Until(() => !boss.activeSelf, 4f);
            Assert.IsFalse(boss.activeSelf);
        }

        [UnityTest]
        public IEnumerator WaveClear_ShowsSmallNotice_ThenLeaves()
        {
            var notice = Object.FindAnyObjectByType<WaveClearNotice>(FindObjectsInactive.Include);
            var boss = Object.FindAnyObjectByType<CombatHud>().transform.Find("BossEntrance").gameObject;
            Assert.IsFalse(notice.gameObject.activeSelf);

            Director.enabled = true;
            Director.Begin();
            yield return Until(() => Director.Wave == 1, 3f);
            Director.SkipTo(44.95f);
            yield return Until(() =>
            {
                if (Director.IsHoldingWave)
                    foreach (var enemy in Spawner.ActiveEnemies.ToArray())
                        if (enemy.IsAlive) enemy.Health.TakeDamage(new DamageInfo(99999f));
                return Director.IsResting;
            }, 8f);

            Assert.IsTrue(notice.gameObject.activeSelf);
            StringAssert.StartsWith("웨이브 1 ", notice.GetComponentInChildren<TMP_Text>().text);
            Assert.IsFalse(boss.activeSelf, "보스 띠는 나오지 않는다");
            yield return Until(() => !notice.gameObject.activeSelf, 3f);
            Assert.IsFalse(notice.gameObject.activeSelf, "쉬는 동안 스스로 사라진다");
            Assert.IsTrue(Director.IsResting);
        }

        [UnityTest]
        public IEnumerator Shop_BuysUpgrade_AndSwitchesWeaponByTab()
        {
            Object.FindAnyObjectByType<ShopLink>().Open();
            Shop.AddGold(1000);
            var before = Shop.Shop.Balance;
            Shop.view.rows[0].buy.onClick.Invoke();
            Assert.AreEqual(1, Shop.Shop.Level(0));
            Assert.Less(Shop.Shop.Balance, before);

            var next = ((int)Shop.view.Weapon + 1) % 6;
            Shop.transform.Find("Shop").GetComponentsInChildren<Button>()
                .Single(button => button.name.StartsWith($"Tab{next}_")).onClick.Invoke();
            Assert.AreEqual(next, (int)Shop.view.Weapon);
            Assert.AreEqual(Shop.Profile(Shop.view.Weapon).displayName,
                Shop.transform.Find("Shop/Weapon Name").GetComponent<TMP_Text>().text);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShopAlert_ShowsWhileSomethingIsAffordable()
        {
            var alert = GameObject.Find("GameUI").transform.Find("ShopHint/Alert").gameObject;
            yield return null;
            Assert.IsTrue(alert.activeSelf, "처음 가진 골드로 살 것이 있다");

            // 살 수 있는 것을 모두 산다.
            for (var i = 0; i < 4; i++)
            {
                while (Shop.Run.BuyStat(i)) { }
                Shop.Run.BuyItem(i);
            }
            foreach (var profile in Shop.profiles)
            {
                Shop.view.Weapon = profile.weapon;
                for (var i = 0; i < profile.rules.Length; i++)
                    while (Shop.Shop.TryBuy(i)) { }
            }
            yield return null;
            Assert.IsFalse(alert.activeSelf, $"{Shop.Shop.Balance}골드로는 살 것이 없다");

            Shop.AddGold(1000);
            yield return null;
            Assert.IsTrue(alert.activeSelf, "골드가 모이면 다시 뜬다");
        }

        [UnityTest]
        public IEnumerator Shop_DisablesButton_WhenUpgradeIsMaxed()
        {
            Object.FindAnyObjectByType<ShopLink>().Open();
            Shop.AddGold(100000);
            foreach (var page in new[] { ShopPage.Weapon, ShopPage.Stats })
            {
                Shop.view.Show(page);
                var buy = Shop.view.rows[0].buy;
                var maxLevel = page == ShopPage.Weapon
                    ? Shop.Profile(Shop.view.Weapon).rules[0].maxLevel
                    : Shop.Run.rules[0].maxLevel;
                for (var i = 0; i < maxLevel; i++)
                {
                    Assert.IsTrue(buy.interactable, $"{page}: {i}단계에서는 살 수 있다");
                    buy.onClick.Invoke();
                }
                Assert.IsFalse(buy.interactable, $"{page}: 끝까지 올리면 골드가 남아도 눌리지 않는다");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Shop_Tooltip_ExplainsWhatThePointerIsOn()
        {
            Object.FindAnyObjectByType<ShopLink>().Open();
            var window = Shop.transform.Find("Shop");
            var weaponTip = window.Find("Weapon Tooltip").gameObject;
            var cardTip = window.Find("Card Tooltip").gameObject;
            yield return null;
            Assert.IsFalse(weaponTip.activeSelf || cardTip.activeSelf, "올리기 전에는 뜨지 않는다");

            foreach (WeaponType weapon in System.Enum.GetValues(typeof(WeaponType)))
            {
                var tab = Shop.view.Tabs[(int)weapon].gameObject;
                Point(tab, ExecuteEvents.pointerEnterHandler);
                yield return null;
                Assert.IsTrue(weaponTip.activeSelf);
                AssertTextFits(weaponTip, weapon);
                Point(tab, ExecuteEvents.pointerExitHandler);

                Shop.view.Weapon = weapon;
                foreach (var row in Shop.view.rows)
                {
                    Point(row.gameObject, ExecuteEvents.pointerEnterHandler);
                    yield return null;
                    Assert.IsTrue(cardTip.activeSelf, $"{weapon}: {row.title.text}");
                    Assert.IsFalse(weaponTip.activeSelf);
                    AssertTextFits(cardTip, weapon);
                    Point(row.gameObject, ExecuteEvents.pointerExitHandler);
                }
            }

            Point(Shop.view.rows[0].gameObject, ExecuteEvents.pointerEnterHandler);
            Shop.view.Show(ShopPage.Stats);
            yield return null;
            Assert.IsFalse(cardTip.activeSelf, "기본 스탯에는 궁극기 효과가 없다");
        }

        private static void Point<T>(GameObject target, ExecuteEvents.EventFunction<T> handler) where T : IEventSystemHandler =>
            ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current), handler);

        private static void AssertTextFits(GameObject tooltip, WeaponType weapon)
        {
            foreach (var text in tooltip.GetComponentsInChildren<TMP_Text>())
            {
                Assert.IsNotEmpty(text.text, $"{weapon}: {text.name}");
                text.ForceMeshUpdate();
                Assert.AreEqual(text.text.Split('\n').Length, text.textInfo.lineCount, $"{weapon}: 줄이 중간에서 끊긴다. {text.text}");
                Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 1f, $"{weapon}: 칸을 넘친다. {text.text}");
            }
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
        public IEnumerator Esc_ClosesShop_WithoutOpeningSettings()
        {
            RouteInput();
            keyboard = InputSystem.AddDevice<Keyboard>();
            var settings = Object.FindAnyObjectByType<SettingsScreen>();
            Object.FindAnyObjectByType<ShopLink>().Open();

            // 톱니로 상점 위에 연 설정은 설정만 닫힌다.
            settings.Open();
            yield return null;
            yield return PressEsc();
            Assert.IsFalse(settings.IsOpen);
            Assert.IsTrue(Shop.gameObject.activeSelf);

            yield return PressEsc();
            Assert.IsFalse(Shop.gameObject.activeSelf);
            Assert.IsFalse(settings.IsOpen, "상점을 닫은 Esc로 설정이 열리지 않는다");
            Assert.AreEqual(1f, Time.timeScale);

            yield return PressEsc();
            Assert.IsTrue(settings.IsOpen, "상점을 닫은 뒤에는 다시 Esc로 설정을 연다");
        }

        [UnityTest]
        public IEnumerator ShopAndItemKeys_FollowSettings()
        {
            RouteInput();
            keyboard = InputSystem.AddDevice<Keyboard>();
            Assert.AreEqual(4, GameKeys.Items.Count);

            // 빈 칸을 고르면 그 칸이 거절된다.
            var chosen = -1;
            Object.FindAnyObjectByType<ItemUser>().Denied += slot => chosen = slot;
            for (var i = 0; i < GameKeys.Items.Count; i++)
            {
                yield return Tap(KeyOf(GameKeys.Items[i]), () => chosen == i);
                Assert.AreEqual(i, chosen, GameKeys.Items[i].Label);
            }

            yield return Tap(KeyOf(GameKeys.Shop), () => Shop.gameObject.activeSelf);
            Assert.IsTrue(Shop.gameObject.activeSelf, "상점 키로 연다");
            yield return Tap(KeyOf(GameKeys.Shop), () => !Shop.gameObject.activeSelf);
            Assert.IsFalse(Shop.gameObject.activeSelf, "같은 키로 닫는다");
        }

        [UnityTest]
        public IEnumerator Settings_OverShop_ExitToTitleOnSecondClick()
        {
            RouteInput();
            mouse = InputSystem.AddDevice<Mouse>();
            Object.FindAnyObjectByType<ShopLink>().Open();
            Object.FindAnyObjectByType<SettingsScreen>().Open();
            yield return Until(() => false, 0.5f);

            var button = Object.FindAnyObjectByType<SettingsExitButton>();
            var label = button.GetComponentInChildren<TMP_Text>();
            var first = label.text;
            Vector2 point = button.transform.position;
            yield return Click(point);
            Assert.AreNotEqual(first, label.text, "한 번 누르면 되묻는다");
            Assert.IsNull(Object.FindAnyObjectByType<TitleScreen>());

            yield return MoveMouse(point + Vector2.up * Screen.height * 0.4f);
            Assert.AreEqual(first, label.text, "벗어나면 없던 일이 된다");

            yield return Click(point);
            yield return Click(point);
            yield return Until(() => Object.FindAnyObjectByType<TitleScreen>(), 5f);
            Assert.IsNotNull(Object.FindAnyObjectByType<TitleScreen>());
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Object.FindAnyObjectByType<SettingsScreen>().Open();
            Assert.IsNull(Object.FindAnyObjectByType<SettingsExitButton>(), "타이틀에서는 숨긴다");
        }

        private IEnumerator MoveMouse(Vector2 point)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return Until(() => false, 0.1f);
        }

        private IEnumerator Click(Vector2 point)
        {
            yield return MoveMouse(point);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            yield return Until(() => false, 0.1f);
            yield return MoveMouse(point);
        }

        private IEnumerator PressEsc()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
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

        }

        [UnityTest]
        public IEnumerator Magazines_CountDown_UntilWeaponChanges()
        {
            var bars = Object.FindAnyObjectByType<CombatHud>().transform.Find("WeaponPanel/Magazines").GetComponentsInChildren<Image>(true);
            for (var i = 0; i < Weapons.Weapons.Count; i++)
            {
                yield return Hold(i);
                Assert.AreEqual(Weapons.CurrentWeapon.ReloadCount + 1, bars.Count(bar => bar.enabled), $"{i}번 무기의 탄창 수");
            }

            yield return Hold((int)WeaponType.BeeSniper);
            var sniper = Weapons.CurrentWeapon;
            sniper.AddFlat(WeaponStatType.ReloadTime, 0.1f - sniper.ReloadTime);
            sniper.AddFlat(WeaponStatType.ChargeTime, -sniper.ChargeTime);
            sniper.AddFlat(WeaponStatType.FireInterval, 0.05f - sniper.FireInterval);
            var off = new System.Collections.Generic.List<int>();
            for (var left = sniper.ReloadCount; left >= 0; left--)
            {
                yield return Until(() =>
                {
                    if (Weapons.CurrentWeapon != sniper || sniper.CurrentAmmo <= 0) return true;
                    Weapons.Execute();
                    Weapons.Release();
                    return false;
                }, 3f);
                if (left == 0) break;
                Weapons.Reload();
                yield return Until(() => sniper.CurrentAmmo > 0, 2f);
                yield return null;
                off.Add(bars.Count(bar => bar.enabled && bar.color == bars[sniper.ReloadCount].color));
            }
            Assert.AreEqual(Enumerable.Range(1, sniper.ReloadCount), off, "장전할 때마다 하나씩 꺼진다");
            Assert.AreNotEqual(sniper, Weapons.CurrentWeapon, "마지막 탄창을 비우면 무기가 바뀐다");
        }

        [UnityTest]
        public IEnumerator Crosshair_FollowsHeldWeapon()
        {
            var crosshair = Object.FindAnyObjectByType<CombatHud>().transform.Find("Aim/Crosshair").GetComponent<Image>();
            var seen = new System.Collections.Generic.HashSet<Sprite>();
            for (var i = 0; i < Weapons.Weapons.Count; i++)
            {
                yield return Hold(i);
                Assert.IsTrue(seen.Add(crosshair.sprite), $"{i}번 무기의 조준선이 앞의 무기와 같다");
            }
        }

        [UnityTest]
        public IEnumerator Sniper_ChargesWhileHeld_AndFiresOnRelease()
        {
            yield return Hold((int)WeaponType.BeeSniper);
            var sniper = (SniperGun)Weapons.CurrentWeapon;
            var scope = Object.FindAnyObjectByType<CombatHud>().transform.Find("Aim/Scope").gameObject;
            var ammo = sniper.CurrentAmmo;
            RouteInput();
            mouse = InputSystem.AddDevice<Mouse>();
            Weapons.GetComponent<PlayerControls>().enabled = true;
            var press = new MouseState().WithButton(MouseButton.Left);

            InputSystem.QueueStateEvent(mouse, press);
            yield return Until(() => sniper.ChargeRatio > 0.3f, 4f);
            yield return null;
            Assert.IsTrue(scope.activeSelf, "모으는 동안 조준경이 뜬다");
            Assert.AreEqual(ammo, sniper.CurrentAmmo, "떼기 전에는 쏘지 않는다");
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Until(() => sniper.CurrentAmmo < ammo, 1f);
            Assert.AreEqual(ammo - 1, sniper.CurrentAmmo, "떼면 한 발 나간다");
            Assert.That(sniper.HitDamage, Is.InRange(sniper.Damage * 0.5f, sniper.Damage * 2f - 1f), "덜 모으면 약하다");
            yield return null;
            Assert.IsFalse(scope.activeSelf);

            InputSystem.QueueStateEvent(mouse, press);
            yield return Until(() => sniper.ChargeRatio >= 1.5f, 5f);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Until(() => sniper.CurrentAmmo < ammo - 1, 1f);
            Assert.AreEqual(sniper.Damage * 3f, sniper.HitDamage, 0.01f, "150%까지 모으면 상점에 적힌 피해의 세 배가 나간다");

            // 모으는 중에 상점을 열면 버린다.
            InputSystem.QueueStateEvent(mouse, press);
            yield return Until(() => sniper.ChargeRatio > 0.2f, 4f);
            Object.FindAnyObjectByType<ShopLink>().Open();
            yield return null;
            yield return null;
            Assert.AreEqual(0f, sniper.ChargeRatio);
            Assert.AreEqual(ammo - 2, sniper.CurrentAmmo);
        }

        [UnityTest]
        public IEnumerator RightClick_UsesUltimateOfHeldWeapon()
        {
            Spawner.DespawnAll();
            var enemy = SpawnStill("Shooter", new Vector3(0f, 0f, 9f), 10f);
            yield return Ready(enemy);
            RouteInput();
            mouse = InputSystem.AddDevice<Mouse>();
            Weapons.GetComponent<PlayerControls>().enabled = true;
            var gauge = Weapons.GetComponent<SkillGauge>();
            var fired = 0;
            Weapons.GetComponent<PlayerControls>().Fired += _ => fired++;
            for (var i = 0; i < Weapons.Weapons.Count; i++)
            {
                yield return Hold(i);
                fired = 0;
                var before = enemy.Health.Current;
                gauge.Add(100f);
                Vector2 point = Camera.main.WorldToScreenPoint(enemy.AttachPoint.position);
                yield return MoveMouse(point);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Right));
                yield return Until(() => gauge.Current < 100f, 1f);
                Assert.Less(gauge.Current, 100f, $"{i}번 무기의 궁극기가 나가지 않았다");
                yield return MoveMouse(point);
                // 스컹크의 폭주는 스스로 때리지 않는다.
                if (i == (int)WeaponType.SkunkSprayer)
                {
                    Assert.IsTrue(((Flamethrower)Weapons.Weapons[i]).IsRampaging);
                    continue;
                }
                // 고슴도치의 가시는 쏘아야 솟고, 시간이 다 되면 다음 무기로 넘어간다. 그동안 플레이어는 다치지 않는다.
                if (i == (int)WeaponType.HedgehogShotgun)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                    var health = Weapons.GetComponent<PlayerHealth>();
                    Assert.IsTrue(health.IsInvincible);
                    yield return Until(() => Weapons.CurrentWeapon != Weapons.Weapons[i], 12f);
                    yield return MoveMouse(point);
                    Assert.Greater(fired, Weapons.Weapons[i].MagazineSize, "시간이 남아 있으면 탄창보다 많이 쏜다");
                    Assert.IsFalse(health.IsInvincible);
                }
                yield return Until(() => enemy.Health.Current < before || !enemy.IsAlive, 4f);
                Assert.Less(enemy.Health.Current, before, $"{i}번 무기의 궁극기가 적을 맞히지 못했다");
                if (i == (int)WeaponType.DogCannon) Assert.Greater(fired, 0, "스스로 쏠 때도 소리와 화면에 알린다");
                // 길고양이가 남아 있으면 다음 무기 대신 적을 맞힌다.
                if (i == (int)WeaponType.CatRepeater) Object.Destroy(Object.FindAnyObjectByType<CatSquad>().gameObject);
                if (!enemy.IsAlive || enemy.Health.Current < 300f)
                {
                    Spawner.DespawnAll();
                    enemy = SpawnStill("Shooter", new Vector3(0f, 0f, 9f), 10f);
                    yield return Ready(enemy);
                }
            }
        }

        // 든 무기를 다 쓴 것으로 하고 다음 무기로 넘긴다.
        private IEnumerator Hold(int number)
        {
            var next = typeof(WeaponController).GetMethod("ReplaceDepletedWeapon",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (Weapons.StoredWeapon == Weapons.Weapons[number]) Weapons.SwapStored();
            for (var i = 0; i < Weapons.Weapons.Count && Weapons.CurrentWeapon != Weapons.Weapons[number]; i++)
                next.Invoke(Weapons, null);
            Assert.AreEqual(Weapons.Weapons[number], Weapons.CurrentWeapon);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hud_ShowsCharge_AndGauge()
        {
            // 연결 코드가 매 프레임 지우지 않게 끄고 HUD만 본다.
            Object.FindAnyObjectByType<CombatHudLink>().enabled = false;
            var hud = Object.FindAnyObjectByType<CombatHud>();
            var aim = hud.transform.Find("Aim");
            var scope = aim.Find("Scope").gameObject;
            var gas = aim.Find("Gas").gameObject;
            Assert.IsFalse(scope.activeSelf || gas.activeSelf, "다른 무기를 들면 아무것도 없다");

            hud.SetCharge(0.6f);
            yield return null;
            Assert.IsTrue(scope.activeSelf);
            Assert.IsFalse(aim.Find("Crosshair").GetComponent<Image>().enabled, "조준경이 조준점을 대신한다");
            var percent = scope.transform.Find("Charge/Percent").GetComponent<TMP_Text>();
            Assert.AreEqual("60%", percent.GetParsedText());
            var arrows = Enumerable.Range(0, 4).Select(n => scope.transform.Find("Charge/Arrow" + n).GetComponent<Image>()).ToArray();
            Assert.AreEqual(arrows[0].color, arrows[2].color, "아래 세 개가 켜진다");
            Assert.AreNotEqual(arrows[0].color, arrows[3].color);

            // 확대 화면은 조준점이 가리키는 곳을 가운데에 두고 더 좁게 본다.
            var lens = scope.GetComponentInChildren<ScopeView>();
            var zoomed = GameObject.Find("Scope Camera").GetComponent<Camera>();
            var ahead = Camera.main.ScreenPointToRay(lens.Center).GetPoint(20f);
            var seen = zoomed.WorldToViewportPoint(ahead);
            Assert.AreEqual(0.5f, seen.x, 0.01f);
            Assert.AreEqual(0.5f, seen.y, 0.01f);
            Assert.IsTrue(zoomed.enabled);

            hud.SetCharge(1f, 1.5f);
            yield return null;
            Assert.AreEqual("100%", percent.GetParsedText());
            Assert.AreEqual(arrows[0].color, arrows[3].color);
            hud.SetCharge(1.3f, 1.5f);
            yield return null;
            Assert.AreEqual("130%", percent.GetParsedText());
            Assert.AreNotEqual(arrows[0].color, arrows[3].color, "100%를 넘긴 만큼 아래부터 색이 바뀐다");
            hud.SetCharge(9f, 1.5f);
            yield return null;
            Assert.AreEqual("150%", percent.GetParsedText());
            Assert.AreEqual(arrows[0].color, arrows[3].color);
            hud.SetCharge(0f);
            Assert.IsFalse(scope.activeSelf, "쏘면 사라진다");
            Assert.IsFalse(zoomed.enabled, "쓰지 않을 때는 그리지 않는다");

            var gasFill = gas.transform.Find("Fill").GetComponent<Image>();
            hud.SetGauge(100f, 100f, 10f);
            Assert.IsTrue(gas.activeSelf);
            var most = gasFill.fillAmount;
            var normal = gasFill.color;
            hud.SetGauge(50f, 100f, 10f);
            Assert.AreEqual(most * 0.5f, gasFill.fillAmount, 0.001f);
            Assert.AreEqual(normal, gasFill.color);
            hud.SetGauge(5f, 100f, 10f);
            Assert.AreNotEqual(normal, gasFill.color, "거의 없으면 빨개진다");
            hud.HideGauge();
            Assert.IsFalse(gas.activeSelf);

            // 스컹크까지 여섯 개를 넣으면 앞의 다섯 개만 회전판에 보인다.
            var skunk = hud.transform.Find("WeaponPanel/Pieces/skunk").gameObject;
            hud.SetWeapons(new[] { 0, 1, 2, 3, 4, 5 });
            Assert.IsFalse(skunk.activeSelf);
            hud.SetWeapons(new[] { 2, 1, 3, 4, 5, 0 });
            Assert.IsTrue(skunk.activeSelf);
            Assert.IsFalse(hud.transform.Find("WeaponPanel/Pieces/dog").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator HudDemo_ChargesBee_AndSpraysSkunk()
        {
            RouteInput();
            mouse = InputSystem.AddDevice<Mouse>();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/0.Works/NKT/00_Scenes/NKT.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return SceneReady("Assets/0.Works/NKT/00_Scenes/NKT.unity");
            yield return Until(() => Time.unscaledDeltaTime < 0.05f, 3f);
            var aim = Object.FindAnyObjectByType<CombatHud>().transform.Find("Aim");
            var scope = aim.Find("Scope").gameObject;
            var percent = scope.transform.Find("Charge/Percent").GetComponent<TMP_Text>();
            var press = new MouseState { position = new Vector2(Screen.width, Screen.height) * 0.5f }.WithButton(MouseButton.Left);

            InputSystem.QueueStateEvent(mouse, press);
            yield return Until(() => percent.text == "100%", 8f);
            Assert.AreEqual("100%", percent.text, "누르고 있으면 다 모인다");
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Until(() => !scope.activeSelf, 1f);
            Assert.IsFalse(scope.activeSelf, "떼면 쏘고 사라진다");

            Object.FindAnyObjectByType<CombatHudDemo>().Swap();
            yield return null;
            var gas = aim.Find("Gas/Fill").GetComponent<Image>();
            var most = gas.fillAmount;
            Assert.IsTrue(gas.isActiveAndEnabled);
            InputSystem.QueueStateEvent(mouse, press);
            yield return Until(() => gas.fillAmount < most * 0.8f, 3f);
            Assert.Less(gas.fillAmount, most * 0.8f, "뿌리면 줄어든다");
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Until(() => gas.fillAmount > most * 0.9f, 4f);
            Assert.Greater(gas.fillAmount, most * 0.9f, "쉬면 다시 찬다");
        }

        [UnityTest]
        public IEnumerator Barricade_Break_BurstsHudBoxes()
        {
            var box = Object.FindAnyObjectByType<CombatHud>().transform.Find("PlayerPanel/Barricade/Box2").GetComponent<Image>();
            var home = box.rectTransform.anchoredPosition;
            Barricade.TakeDamage(new DamageInfo(99999f));
            yield return Until(() => box.rectTransform.anchoredPosition.y > home.y + 100f, 4f);
            Assert.Greater(box.rectTransform.anchoredPosition.y, home.y + 100f, "상자가 칸 밖으로 튀어나온다");
            Assert.AreEqual("box_broken", box.sprite.name);
            yield return Until(() => box.sprite.name == "box_empty" && box.color.a >= 1f, 8f);
            Assert.AreEqual("box_empty", box.sprite.name);
            Assert.AreEqual(1f, box.color.a, 0.01f);
            Assert.AreEqual(home, box.rectTransform.anchoredPosition, "빈 칸은 제자리에 남는다");
            Assert.AreEqual(Vector3.one, box.rectTransform.localScale);
        }

        [UnityTest]
        public IEnumerator Trigger_WhileReloading_ClicksOncePerPress()
        {
            RouteInput();
            mouse = InputSystem.AddDevice<Mouse>();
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
        private void RouteInput()
        {
            var settings = InputSystem.settings;
            focus = settings.backgroundBehavior;
            routing = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [TearDown]
        public void UnplugDevices()
        {
            if (mouse == null && keyboard == null) return;
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            mouse = null;
            keyboard = null;
            InputSystem.settings.backgroundBehavior = focus;
            InputSystem.settings.editorInputBehaviorInPlayMode = routing;
        }

        // 이 컴퓨터에서 키 설정을 바꿨어도 그 키를 누른다.
        private Key KeyOf(GameKey key)
        {
            var control = keyboard.TryGetChildControl<KeyControl>(key.Path[(key.Path.IndexOf('/') + 1)..]);
            if (control == null) Assert.Ignore($"{key.Label}: 키보드가 아닌 {key.Path}에 물려 있다");
            return control.keyCode;
        }

        private IEnumerator Tap(Key key, System.Func<bool> done)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return Until(done, 1f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private IEnumerator Press(float seconds)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            yield return Until(() => false, seconds);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Until(() => false, 0.1f);
        }

        [UnityTest]
        public IEnumerator Defeat_ShowsGameOver_AndRestartsClean()
        {
            Shop.AddGold(777);
            Director.enabled = true;
            Player.TakeDamage(new DamageInfo(99999f));
            // 쓰러지는 순간에 연 상점은 스스로 닫혀 결과 화면을 막지 않는다.
            Object.FindAnyObjectByType<ShopLink>().Open();
            yield return Until(() => Time.timeScale > 0f, 1f);
            Assert.IsFalse(Shop.gameObject.activeSelf);
            var gameOver = Object.FindAnyObjectByType<GameOverScreen>();
            yield return Until(() => gameOver.IsOpen, 5f);
            Assert.IsTrue(gameOver.IsOpen);
            Assert.AreEqual(SurvivalState.Failed, Director.State);
            Assert.AreEqual(0f, Time.timeScale);

            // 등장 연출이 끝나야 고를 수 있다. 고르면 화면을 덮은 뒤 씬을 다시 연다.
            yield return Until(() =>
            {
                if (gameOver) gameOver.Choose(0);
                return !gameOver;
            }, 5f);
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
            // 게임은 끝이 없는 판이므로, 마지막 보스를 잡으면 이기는 판으로 바꿔서 확인한다.
            Write(config, "<Duration>k__BackingField", 300f);
            Write(config, "<RestTime>k__BackingField", 0.4f);
            var bosses = new SerializedObject(config).FindProperty("bosses");
            bosses.arraySize = 1;
            bosses.GetArrayElementAtIndex(0).FindPropertyRelative("time").floatValue = 0f;
            bosses.GetArrayElementAtIndex(0).FindPropertyRelative("prefab").objectReferenceValue = LoadEnemy("Boss");
            bosses.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            Write(Director, "config", config);
            var cleared = 0;
            Director.Cleared += () => cleared++;
            Director.enabled = true;
            Director.Begin();
            yield return Until(() => System.Array.Exists(
                System.Linq.Enumerable.ToArray(Spawner.ActiveEnemies),
                enemy => enemy.Data.IsBoss && enemy.IsAlive && enemy.State != EnemyState.Spawning), 8f);
            var boss = System.Array.Find(
                System.Linq.Enumerable.ToArray(Spawner.ActiveEnemies),
                enemy => enemy.Data.IsBoss && enemy.IsAlive);
            Assert.IsNotNull(boss, "협회장이 나와야 한다");
            var leftover = SpawnStill("Shooter", new Vector3(0f, 0f, 9f));
            var gold = Shop.Shop.Balance;
            boss.Health.TakeDamage(new DamageInfo(99999f));
            yield return Until(() => Director.State == SurvivalState.Cleared, 4f);
            yield return Until(() => Time.timeScale == 0f, 6f);

            Assert.AreEqual(1, cleared);
            Assert.AreEqual(SurvivalState.Cleared, Director.State);
            Assert.IsFalse(leftover.IsAlive);
            Assert.AreEqual(gold + boss.Data.Gold, Shop.Shop.Balance, "물러난 졸개는 골드를 주지 않는다");
            Assert.AreEqual(0f, Time.timeScale, "결과 창이 뜨면 시간이 멈춘다");
            var result = Object.FindAnyObjectByType<GameOverScreen>();
            Assert.IsTrue(result.IsOpen);
            Assert.AreEqual("게임 클리어", result.transform.Find("Window/Title").GetComponent<TMP_Text>().text);
        }
    }
}
