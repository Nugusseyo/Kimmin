using System.IO;
using System.Linq;
using JCJ.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>실제 프리팹과 데이터가 바로 게임에 쓸 수 있는 상태인지 검사한다.</summary>
    public sealed class PrefabTests : EnemyTestBase
    {
        private const string Folder = "Assets/0.Works/JCJ/";
        private const string SystemPrefab = "EnemySystem";

        // 폴더에 넣은 프리팹은 이름을 적지 않아도 모두 검사한다.
        private static readonly string[] AllPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Folder + "Prefabs" })
            .Select(guid => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
        private static readonly string[] Enemies =
            AllPrefabs.Where(name => Load(name).TryGetComponent<Enemy>(out _)).ToArray();
        private static readonly string[] Minions =
            Enemies.Where(name => !Load(name).TryGetComponent<BossController>(out _)).ToArray();

        [Test]
        public void Prefab_HasNoMissingScriptOrReference([ValueSource(nameof(AllPrefabs))] string name) =>
            Assert.IsEmpty(EnemyChecker.FindBrokenReferences(Load(name)));

        [Test]
        public void Enemy_PassesTheCheckerMenu([ValueSource(nameof(Enemies))] string name) =>
            Assert.IsEmpty(EnemyChecker.Check(Load(name).GetComponent<Enemy>()));

        [Test]
        public void EveryEnemyData_BelongsToOnePrefab()
        {
            var used = Enemies.Select(name => Load(name).GetComponent<Enemy>().Data).ToArray();
            var made = AssetDatabase.FindAssets("t:EnemyData", new[] { Folder + "Data" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid)));
            CollectionAssert.AreEquivalent(made, used, "쓰이지 않거나 둘이 함께 쓰는 데이터가 있다");
            CollectionAssert.AllItemsAreUnique(used.Select(data => data.DisplayName), "소개에 같은 이름이 두 번 나온다");
            CollectionAssert.AllItemsAreUnique(used.Select(data => data.Tip), "소개 문구를 그대로 복사한 적이 있다");
        }

        [Test]
        public void EnemyData_IsInPlayableRange([ValueSource(nameof(Enemies))] string name)
        {
            var enemy = Load(name).GetComponent<Enemy>();
            var data = enemy.Data;
            Assert.Greater(data.MaxHealth, 0f);
            Assert.GreaterOrEqual(data.MaxShield, 0f);
            Assert.GreaterOrEqual(data.AttackRange, 1f);
            Assert.GreaterOrEqual(data.AttackInterval, 0.1f);
            Assert.GreaterOrEqual(data.DeathDuration, 0.5f, "쓰러지는 동작이 보일 시간이 있어야 한다");
            Assert.AreEqual(!Minions.Contains(name), data.IsBoss);
        }

        [Test]
        public void Bosses_KeepTheirOwnKitsAndData()
        {
            CheckBoss("Enemy_Boss_Shout", "시위 대장", 900f, 200, new[] { "왼쪽 스피커", "오른쪽 스피커" });
            CheckBoss("Enemy_Boss_Shield", "진압 대장", 1700f, 300, new[] { "경광등" });
            CheckBoss("Enemy_Boss", "퍼리 반대 협회장", 2800f, 400, new[] { "왼쪽 어깨", "확성기", "오른쪽 어깨" });

            var shout = Load("Enemy_Boss_Shout");
            var shoutShots = shout.GetComponents<BarragePattern>();
            Assert.AreEqual("야!", shoutShots.Single(shot => !shot.loud).warning);
            var loud = shoutShots.Single(shot => shot.loud);
            Assert.AreEqual("야!", loud.warning);
            CollectionAssert.AreEquivalent(shout.GetComponentsInChildren<EnemyWeakPoint>(true), loud.weakPoints,
                "거대한 고함은 스피커를 연다");
            foreach (var weakPoint in loud.weakPoints)
            {
                Assert.IsTrue(weakPoint.breakable, $"{weakPoint.label}: 부술 수 없으면 고함을 막을 수 없다");
                Assert.IsFalse(weakPoint.alwaysExposed, $"{weakPoint.label}: 모을 때만 열려야 한다");
            }
            Assert.IsEmpty(shoutShots.Single(shot => !shot.loud).weakPoints, "작은 고함은 격추로 막는다");
            Assert.IsTrue(shout.GetComponent<EnemyView>().stunEffect, "기절한 것이 눈에 보여야 한다");
            Assert.AreEqual("시위대 집결!", shout.GetComponent<SummonPattern>().warning);
            Assert.AreNotEqual("Enemy_Tank", shout.GetComponent<SummonPattern>().minionPrefab.name);
            Assert.IsFalse(shout.GetComponent<SummonPattern>().minionPrefab.Data.IsBoss);
            Assert.IsNull(shout.GetComponent<ChargePattern>());
            Assert.IsNull(shout.GetComponent<RallyPattern>());
            Assert.IsNull(shout.GetComponent<IncitePattern>());

            var shield = Load("Enemy_Boss_Shield");
            var shieldLine = shield.GetComponent<SummonPattern>();
            Assert.AreEqual("Enemy_Tank", shieldLine.minionPrefab.name, "진압 대장은 진압대원을 부른다");
            Assert.AreEqual(2, new SerializedObject(shieldLine).FindProperty("count").intValue);
            var line = new SerializedObject(shieldLine);
            Assert.Greater(line.FindProperty("centerGap").floatValue, 2f, "방패줄은 보스 앞 가운데를 비운다");
            Assert.IsTrue(line.FindProperty("holdLine").boolValue, "명령 전에는 바리케이드까지 붙지 않는다");
            Assert.Less(line.FindProperty("forward").floatValue, 4f, "방패줄은 보스 옆에 선다");
            Assert.AreEqual("엄호해!", shieldLine.warning);
            var incite = shield.GetComponent<IncitePattern>();
            Assert.IsNotEmpty(incite.weakPoints, "명령을 끊을 약점이 있어야 한다");
            Assert.AreEqual("경광등", incite.weakPoints[0].label, "진격은 방패의 경광등을 연다");
            Assert.AreEqual("진격!", incite.warning);
            Assert.IsNull(shield.GetComponent<BarragePattern>());
            Assert.IsNull(shield.GetComponent<ChargePattern>());
            Assert.IsNull(shield.GetComponent<RallyPattern>());
            Assert.IsTrue(shield.GetComponent<EnemyView>().stunEffect, "기절한 것이 눈에 보여야 한다");

            var boss = Load("Enemy_Boss");
            var controller = boss.GetComponent<BossController>();
            var charge = boss.GetComponent<ChargePattern>();
            Assert.IsNotEmpty(charge.weakPoints);
            Assert.IsTrue(charge.shockwave, "파동이 보이지 않으면 갑자기 피해만 들어온다");
            foreach (var weakPoint in charge.weakPoints)
            {
                Assert.IsTrue(weakPoint.breakable, $"{weakPoint.label}: 부술 수 없으면 차지를 막을 수 없다");
                Assert.IsFalse(weakPoint.alwaysExposed, $"{weakPoint.label}: 모을 때만 열려야 한다");
                Assert.AreNotEqual("확성기", weakPoint.label, "차지는 어깨만 연다");
            }
            var rally = boss.GetComponent<RallyPattern>();
            Assert.AreEqual("확성기", rally.weakPoints[0].label, "연설은 확성기를 연다");
            Assert.IsNotEmpty(rally.lines, "연설 중에는 할 말이 보여야 한다");
            CollectionAssert.AllItemsAreNotNull(rally.lines);
            Assert.IsTrue(rally.lines.All(item => item.Length > 0), "빈 연설 문구가 있으면 안 된다");
            Assert.AreSame(rally, controller.patterns[0], "협회장은 연설부터 한다");
            Assert.AreSame(charge, controller.patterns[1]);
            Assert.IsEmpty(charge.warning, "차지는 문구 대신 모으는 동작으로 알린다");
            Assert.IsNull(boss.GetComponent<BarragePattern>());
            Assert.IsNull(boss.GetComponent<SummonPattern>());
            Assert.IsNull(boss.GetComponent<IncitePattern>());
            Assert.IsTrue(boss.GetComponent<EnemyView>().stunEffect, "기절한 것이 눈에 보여야 한다");
        }

        [Test]
        public void SurvivalConfig_EveryWaveIsPlayable()
        {
            var config = AssetDatabase.LoadAssetAtPath<SurvivalConfig>(Folder + "Data/SurvivalConfig.asset");
            Assert.IsNotEmpty(config.phases);
            Assert.AreEqual(0f, config.phases.Min(phase => phase.startTime), "시작하자마자 첫 웨이브가 있어야 한다");
            CollectionAssert.AllItemsAreUnique(config.phases.Select(phase => phase.startTime));
            for (var i = 0; i < config.phases.Length; i++)
            {
                var phase = config.phases[i];
                if (!config.IsEndless) Assert.Less(phase.startTime, config.Duration, $"{i}번 구간은 게임이 끝날 때까지 오지 않는다");
                Assert.Greater(phase.spawnInterval, 0f);
                Assert.Greater(phase.healthMultiplier, 0f);
                Assert.Greater(phase.damageMultiplier, 0f);
                Assert.IsNotEmpty(phase.entries, $"{i}번 구간에 나올 적이 없다");
                foreach (var entry in phase.entries)
                {
                    Assert.IsTrue(entry.prefab, $"{i}번 구간에 빈 프리팹이 있다");
                    Assert.IsFalse(entry.prefab.Data.IsBoss, $"{i}번 구간의 졸개 목록에 보스가 있다");
                    Assert.Greater(entry.weight, 0f, $"{i}번 구간의 {entry.prefab.name}은 나오지 않는다");
                }
            }
            Assert.AreEqual(3, config.bosses.Length, "보스는 시위 대장, 진압 대장, 협회장 순이다");
            CollectionAssert.AreEqual(
                new[] { "Enemy_Boss_Shout", "Enemy_Boss_Shield", "Enemy_Boss" },
                config.bosses.Select(boss => boss.prefab.name));
            CollectionAssert.AreEqual(new[] { 120f, 240f, 360f }, config.bosses.Select(boss => boss.time));
            foreach (var boss in config.bosses)
            {
                Assert.IsTrue(boss.prefab, "보스 목록에 빈 프리팹이 있다");
                Assert.IsTrue(boss.prefab.Data.IsBoss);
                if (!config.IsEndless) Assert.Less(boss.time + 3f, config.Duration, "보스와 싸울 시간이 있어야 한다");
            }
            Assert.Greater(config.HealthScale, 0f);
            Assert.Greater(config.DamageScale, 0f);
        }

        [Test]
        public void EnemySystem_ComesReadyToPlay()
        {
            var system = Load(SystemPrefab);
            var spawner = system.GetComponentInChildren<EnemySpawner>(true);
            var director = system.GetComponentInChildren<SurvivalDirector>(true);
            Assert.AreSame(spawner, director.spawner);
            Assert.AreSame(spawner, system.GetComponentInChildren<WeakPointHud>(true).spawner);
            Assert.AreSame(director, system.GetComponentInChildren<WeakPointHud>(true).director);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<SurvivalConfig>(Folder + "Data/SurvivalConfig.asset"),
                director.config);
            Assert.Greater(spawner.spawnPoints.Length, 1);
            foreach (var point in spawner.spawnPoints)
                Assert.Greater(point.position.z, director.config.BossPrefab.Data.AttackRange, "적은 멀리 앞에서 나온다");
            Assert.IsTrue(system.GetComponentInChildren<EnemyEffects>(true));
            Assert.IsTrue(system.GetComponentInChildren<EnemySounds>(true));
            Assert.IsTrue(system.GetComponentInChildren<HitFeedbackHud>(true));
            Assert.IsTrue(system.GetComponentInChildren<HealthBarHud>(true));
        }

        [Test]
        public void Tank_HasShieldHealthAndNoWeakPoint()
        {
            var tank = Load("Enemy_Tank").GetComponent<Enemy>();
            Assert.Greater(tank.Data.MaxShield, 0f, "방패 적은 쉴드 피로 버틴다");
            Assert.IsEmpty(tank.GetComponentsInChildren<EnemyWeakPoint>(true), "머리 약점은 없다");
            Assert.IsTrue(tank.GetComponentInChildren<EnemyShield>(), "방패는 그대로 맞는다");
        }

        [Test]
        public void MeleeEnemies_FiveFitInFrontOfPlayer(
            [Values("Enemy_Rusher", "Enemy_Rusher_Worker", "Enemy_Tank")] string name)
        {
            var settings = new SerializedObject(Load(SystemPrefab).GetComponent<EnemySpawner>());
            var slots = new AttackSlots(Vector3.zero, Vector3.forward, settings.FindProperty("arcDegrees").floatValue,
                settings.FindProperty("slotSpacing").floatValue, settings.FindProperty("meleeSlots").intValue);
            var enemy = Track(Object.Instantiate(Load(name))).GetComponent<Enemy>();
            enemy.Spawn(CreateContext());
            var room = new Footprint(enemy.BodyWidth * 0.5f);
            for (var i = 0; i < 5; i++)
                Assert.IsTrue(slots.Reserve(new object(), enemy.Data.AttackRange, room, Vector3.forward * 30f, out _),
                    $"{i + 1}번째 적이 공격하지 못하고 뒤에서 기다린다. 몸 폭 {enemy.BodyWidth:0.00}m");
        }

        [Test]
        public void Minion_WalksInAndDealsItsDamage([ValueSource(nameof(Minions))] string name)
        {
            var enemy = CreateSpawner().SpawnAt(Load(name).GetComponent<Enemy>(), Vector3.forward * 20f);
            AdvanceUntil(() => Player.Hits.Count == 2, "플레이어를 두 번 때림", enemy);
            foreach (var hit in Player.Hits) Assert.AreEqual(enemy.Data.Damage, hit.Amount, 0.001f);
            Assert.AreEqual(enemy.Data.AttackRange, DistanceToPlayer(enemy), enemy.Data.StrafeWidth + 0.3f,
                "정해진 거리에서 싸운다");
        }

        [Test]
        public void ShoutBoss_FiresFromItsMegaphone()
        {
            var boss = Track(Object.Instantiate(Load("Enemy_Boss_Shout"))).GetComponent<Enemy>();
            boss.data = Track(Object.Instantiate(boss.Data));
            boss.data.TelegraphTime = 0f;
            var controller = boss.GetComponent<BossController>();
            var barrage = boss.GetComponents<BarragePattern>().First(shot => !shot.loud);
            controller.patterns = new BossPattern[] { barrage };
            // 편집 모드의 기다림은 실제 시간으로 재므로, 보려는 것이 아닌 시간은 없앤다.
            boss.GetComponent<EnemyView>().attackLead = 0f;
            Set(barrage, "waveInterval", 0f);
            Set(controller, "restTime", 0f);
            Spawn(boss, boss.Data.AttackRange);
            AdvanceUntil(() => boss.State == EnemyState.Attacking, "보스가 자리에 도착", boss);
            for (var i = 0; i < 100 && Events.Fired.Count == 0; i++) AdvanceTasks();

            Assert.IsNotEmpty(Events.Fired);
            Assert.Less(Vector3.Distance(barrage.muzzle.position, Events.Fired[0].transform.position), 1f,
                "발밑이 아니라 확성기에서 쏜다");
        }

        [Test]
        public void Chairman_ChargeCanBeStoppedAndStuns()
        {
            var boss = Track(Object.Instantiate(Load("Enemy_Boss"))).GetComponent<Enemy>();
            boss.data = Track(Object.Instantiate(boss.Data));
            boss.data.TelegraphTime = 0f;
            var controller = boss.GetComponent<BossController>();
            controller.patterns = new BossPattern[] { boss.GetComponent<ChargePattern>() };
            boss.GetComponent<EnemyView>().attackLead = 0f;
            Set(controller, "restTime", 0f);
            Set(controller, "stunTime", 1000f);
            Spawn(boss, boss.Data.AttackRange);
            AdvanceUntil(() => boss.State == EnemyState.Attacking, "보스가 자리에 도착", boss);
            for (var i = 0; i < 100 && !boss.WeakPoints[0].IsAlive; i++) AdvanceTasks();

            var stars = boss.GetComponent<EnemyView>().stunEffect;
            Assert.IsFalse(stars.activeSelf);
            foreach (var weakPoint in boss.GetComponent<ChargePattern>().weakPoints)
            {
                Assert.IsTrue(weakPoint.IsAlive, $"{weakPoint.label}: 모으는 동안 열린다");
                weakPoint.TakeDamage(new DamageInfo(weakPoint.breakHealth));
            }
            Assert.IsFalse(boss.GetComponent<RallyPattern>().weakPoints[0].IsAlive, "차지 중에는 확성기가 닫혀 있다");
            AdvanceTasks();
            Assert.IsTrue(controller.IsStunned);
            Assert.IsTrue(stars.activeSelf, "머리 위에 별이 돈다");
        }

        [Test]
        public void PrefabProps_LandOnGroundAndRestore()
        {
            var checkedCount = 0;
            foreach (var name in Enemies)
            {
                var enemy = Track(Object.Instantiate(Load(name), Vector3.up * 3f, Quaternion.identity));
                foreach (var prop in enemy.GetComponentsInChildren<EnemyProp>())
                {
                    var position = prop.transform.localPosition;
                    prop.Drop(enemy.transform, 0f, 0.8f);
                    for (var i = 0; i < 60; i++) prop.Advance(1f / 60f);

                    var lowest = float.MaxValue;
                    foreach (var renderer in prop.GetComponentsInChildren<Renderer>())
                        lowest = Mathf.Min(lowest, renderer.bounds.min.y);
                    Assert.AreEqual(0f, lowest, 0.08f, $"{name}/{prop.transform.parent.name}");

                    prop.Restore();
                    Assert.AreEqual(position, prop.transform.localPosition);
                    checkedCount++;
                }
            }
            Assert.Greater(checkedCount, 0);
        }

        private static void CheckBoss(string prefabName, string displayName, float health, int gold, string[] weakLabels)
        {
            var boss = Load(prefabName);
            var controller = boss.GetComponent<BossController>();
            CollectionAssert.AreEquivalent(boss.GetComponents<BossPattern>(),
                controller.patterns.Concat(controller.enragedPatterns), $"{prefabName}: 붙인 패턴은 모두 목록에 있어야 쓰인다");
            Assert.IsEmpty(controller.enragedPatterns, $"{prefabName}: 페이즈 없이 자기 패턴만 반복한다");
            var data = boss.GetComponent<Enemy>().Data;
            Assert.AreEqual(displayName, data.DisplayName);
            Assert.AreEqual(health, data.MaxHealth);
            Assert.AreEqual(gold, data.Gold);
            CollectionAssert.AreEquivalent(weakLabels,
                boss.GetComponentsInChildren<EnemyWeakPoint>(true).Select(weakPoint => weakPoint.label));
            Assert.AreEqual(2, boss.GetComponent<BossFootsteps>().feet.Length);
            Assert.Less(boss.GetComponent<DeathImpact>().delay, data.DeathDuration,
                "사라지기 전에 땅에 쓰러져야 한다");
        }

        private static GameObject Load(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}Prefabs/{name}.prefab");
            Assert.IsNotNull(prefab, $"{name}.prefab이 없다");
            return prefab;
        }
    }
}
