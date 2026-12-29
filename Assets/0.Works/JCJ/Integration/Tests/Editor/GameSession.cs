using System;
using System.Collections;
using System.Collections.Generic;
using JJM.Shop;
using JCJ.Ranking;
using JYG.Weapons;
using Kimmin.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace JCJ.Integration.Tests
{
    /// <summary>통합 씬을 실제로 플레이하는 테스트의 공통 준비. 적은 시험마다 직접 부른다.</summary>
    public abstract class GameSession
    {
        internal const string ScenePath = "Assets/0.Works/JCJ/Scenes/Game.unity";

        private const string RankingKey = "ranking.test";

        private readonly List<string> problems = new List<string>();
        private Camera view;

        protected EnemySpawner Spawner { get; private set; }
        protected SurvivalDirector Director { get; private set; }
        protected WeaponController Weapons { get; private set; }
        protected WeaponUpgrades Upgrades { get; private set; }
        protected ShopInstaller Shop { get; private set; }
        protected PlayerHealth Player { get; private set; }
        protected BarricadeHealth Barricade { get; private set; }

        [UnitySetUp]
        public IEnumerator EnterGame()
        {
            yield return new EnterPlayMode();
            // 시험으로 끝낸 판이 실제 랭킹이나 서버에 남지 않게 한다.
            PlayerPrefs.DeleteKey(RankingKey);
            Rankings.Reset(new LocalRanking(RankingKey));
            problems.Clear();
            Application.logMessageReceived += OnLog;
            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return SceneReady(ScenePath);
            // 설정 기본값은 다른 창으로 가면 게임을 멈춘다. 에디터가 뒤에 있어도 시험이 흐르게 한다.
            Application.runInBackground = true;
            FindParts();
            Director.enabled = false;
            Weapons.GetComponent<PlayerControls>().enabled = false;
        }

        [UnityTearDown]
        public IEnumerator LeaveGame()
        {
            Application.logMessageReceived -= OnLog;
            yield return new ExitPlayMode();
            Rankings.Reset(null);
            PlayerPrefs.DeleteKey(RankingKey);
            Assert.IsEmpty(problems, "플레이 중에 경고나 오류가 나왔다");
        }

        // 에디터에 다른 씬이 열려 있으면 바뀌기 전의 물건을 집을 수 있으므로 다 바뀔 때까지 기다린다.
        protected static IEnumerator SceneReady(string path)
        {
            var limit = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().path != path && Time.realtimeSinceStartup < limit) yield return null;
            Assert.AreEqual(path, SceneManager.GetActiveScene().path, "씬이 열리지 않았다");
            for (var i = 0; i < 3; i++) yield return null;
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Log) problems.Add(message);
        }

        protected void FindParts()
        {
            Spawner = Object.FindAnyObjectByType<EnemySpawner>();
            Director = Object.FindAnyObjectByType<SurvivalDirector>();
            Weapons = Object.FindAnyObjectByType<WeaponController>();
            Upgrades = Object.FindAnyObjectByType<WeaponUpgrades>();
            Shop = Object.FindAnyObjectByType<ShopInstaller>(FindObjectsInactive.Include);
            Player = Weapons.GetComponent<PlayerHealth>();
            Barricade = Object.FindAnyObjectByType<BarricadeHealth>();
            view = Camera.main;
        }

        protected static Enemy LoadEnemy(string name) => AssetDatabase
            .LoadAssetAtPath<GameObject>($"Assets/0.Works/JCJ/Prefabs/Enemy_{name}.prefab").GetComponent<Enemy>();

        /// <summary>제자리에 서 있기만 하는 적.</summary>
        protected Enemy SpawnStill(string name, Vector3 position, float health = 1f)
        {
            var template = Object.Instantiate(LoadEnemy(name));
            template.gameObject.SetActive(false);
            var data = Object.Instantiate(template.Data);
            Write(data, "<MoveSpeed>k__BackingField", 0f);
            Write(template, "data", data);
            return Spawner.SpawnAt(template, position, new EnemyPower(health));
        }

        protected static void Write(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (value is Object reference) property.objectReferenceValue = reference;
            else property.floatValue = (float)value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>월드의 한 점을 화면에서 조준해 쏘고 탄환이 모두 사라질 때까지 기다린다.</summary>
        protected IEnumerator Shoot(int weaponNumber, Vector3 point)
        {
            Aim(point);
            var weapon = Weapons.Weapons[weaponNumber];
            weapon.Execute();
            // 모아 쏘는 무기는 다 모은 뒤에 뗀다.
            if (weapon is IChargeWeapon charge)
            {
                yield return Until(() => charge.ChargeRatio >= 1f, 5f);
                weapon.Release();
            }
            // 발사 동작이 있는 무기는 탄환이 조금 뒤에 나온다.
            yield return Until(() => Object.FindAnyObjectByType<Projectile>(), 0.5f);
            yield return Until(() => !Object.FindAnyObjectByType<Projectile>(), 4f);
            yield return null;
        }

        protected void Aim(Vector3 point) => Weapons.GetComponent<WeaponAim>().Aim(view.WorldToScreenPoint(point));

        protected static IEnumerator Until(Func<bool> condition, float seconds)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        protected static IEnumerator Ready(params Enemy[] enemies) =>
            Until(() => Array.TrueForAll(enemies, enemy => enemy.State != EnemyState.Spawning), 3f);

        protected void Buy(WeaponType weapon, UpgradeStat stat)
        {
            Shop.view.Weapon = weapon;
            var index = Array.FindIndex(Shop.Profile(weapon).rules, rule => rule.stat == stat);
            Shop.view.rows[index].buy.onClick.Invoke();
        }
    }
}
