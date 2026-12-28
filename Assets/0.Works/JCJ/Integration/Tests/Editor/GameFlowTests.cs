using System.Collections;
using System.Linq;
using JJM.Shop;
using JYG.Weapons;
using Kimmin.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace JCJ.Integration.Tests
{
    /// <summary>골드, 상점, HUD, 바리케이드, 승패와 다시 시작이 이어지는지 확인한다.</summary>
    public sealed class GameFlowTests : GameSession
    {
        [UnityTest]
        public IEnumerator Weapons_FollowShopOrderAndValues()
        {
            Assert.AreEqual(5, Weapons.Weapons.Count);
            for (var i = 0; i < Weapons.Weapons.Count; i++)
            {
                var weapon = Weapons.Weapons[i];
                var profile = Shop.Profile((WeaponType)i);
                Assert.AreEqual(profile.displayName, weapon.Data.DisplayName);
                Assert.AreEqual(i, weapon.Data.ProjectilePrefab.GetComponent<WeaponBullet>().WeaponNumber);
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
            var feed = Object.FindAnyObjectByType<CombatHud>().transform.Find("FeedPanel/Amount").GetComponent<TMP_Text>();
            var start = Shop.Shop.Balance;
            Assert.AreEqual(start.ToString("N0"), feed.text);

            var enemy = SpawnStill("Shooter", new Vector3(0f, 0f, 9f));
            yield return Ready(enemy);
            enemy.Health.TakeDamage(new DamageInfo(9999f));
            Assert.AreEqual(start + enemy.Data.Gold, Shop.Shop.Balance);
            Assert.AreEqual((start + enemy.Data.Gold).ToString("N0"), feed.text);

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
        public IEnumerator Defeat_ShowsResult_AndRestartsClean()
        {
            Shop.AddGold(777);
            Director.enabled = true;
            Player.TakeDamage(new DamageInfo(99999f));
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
