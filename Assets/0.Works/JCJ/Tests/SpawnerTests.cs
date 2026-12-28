using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JCJ.Tests
{
    /// <summary>스포너의 최대 수, 풀 재사용, 정리, 잘못 연결했을 때의 오류 안내.</summary>
    public sealed class SpawnerTests : EnemyTestBase
    {
        [Test]
        public void Spawn_StopsAtMaxAlive_ButSpawnAtDoesNot()
        {
            var spawner = CreateSpawner(item => item.maxAlive = 3);
            var prefab = CreateMelee();
            for (var i = 0; i < 3; i++) Assert.IsNotNull(spawner.Spawn(prefab));
            Assert.IsNull(spawner.Spawn(prefab), "최대 수를 넘으면 나오지 않는다");
            Assert.AreEqual(3, spawner.AliveCount);

            Assert.IsNotNull(spawner.SpawnAt(prefab, Vector3.forward * 20f), "보스와 졸개는 최대 수와 관계없이 나온다");
            Assert.AreEqual(4, Events.Spawned.Count, "실제로 나온 적만 알린다");
        }

        [Test]
        public void Spawn_NeverUsesSamePointTwiceInARow()
        {
            var spawner = CreateSpawner(item => item.maxAlive = 100);
            var prefab = CreateMelee();
            var last = spawner.Spawn(prefab).transform.position.x;
            for (var i = 0; i < 40; i++)
            {
                var x = spawner.Spawn(prefab).transform.position.x;
                Assert.Greater(Mathf.Abs(x - last), 5f, "방금 나온 곳에서 또 나왔다");
                last = x;
            }
        }

        [Test]
        public void KilledEnemy_ReturnsToPoolAndComesBackLikeNew()
        {
            var spawner = CreateSpawner();
            var prefab = CreateMelee(data => data.DeathDuration = 0.5f);
            AddWeakPoint(prefab, breakHealth: 5f);
            var oldDied = 0;
            var enemy = spawner.SpawnAt(prefab, Vector3.forward * 5f);
            enemy.Died += _ => oldDied++;
            var weakPoint = enemy.WeakPoints[0];
            AdvanceUntil(() => enemy.State == EnemyState.Attacking, "공격 자리에 도착", enemy);
            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.IsTrue(weakPoint.IsBroken);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.AreEqual(1, spawner.AliveCount, "쓰러지는 동안에는 남아 있다");
            Advance(0.6f, spawner);
            Assert.AreEqual(0, spawner.AliveCount, "연출이 끝나면 반납한다");
            Assert.IsFalse(enemy.gameObject.activeSelf);

            var again = spawner.SpawnAt(prefab, new Vector3(4f, 0f, 20f), new EnemyPower(2f));
            Assert.AreSame(enemy, again, "풀에서 같은 적을 다시 써야 이 테스트가 의미 있다");
            Assert.AreEqual(EnemyState.Spawning, again.State);
            Assert.AreEqual(new Vector3(4f, 0f, 20f), again.transform.position);
            Assert.AreEqual(60f, again.Health.Current);
            Assert.AreEqual(60f, again.Health.Max);
            Assert.IsTrue(weakPoint.IsAlive);
            Assert.AreEqual(2, Events.Spawned.Count);

            Advance(1f, spawner);
            Assert.AreEqual(EnemyState.Approaching, again.State, "다시 걸어온다");
            Assert.IsTrue(again.GetComponentInChildren<BoxCollider>().enabled, "다시 맞을 수 있다");
            again.Health.TakeDamage(new DamageInfo(999f));
            Assert.AreEqual(2, Events.Killed.Count);
            Assert.AreEqual(1, oldDied, "지난번 구독은 한 번만 불린다");
        }

        [Test]
        public void DespawnAll_ClearsEverythingWithoutGold()
        {
            var spawner = CreateSpawner();
            var shooter = CreateShooter();
            var despawned = 0;
            var first = spawner.SpawnAt(shooter, Vector3.forward * 8f);
            for (var i = 0; i < 2; i++) spawner.SpawnAt(shooter, Vector3.forward * 20f);
            foreach (var enemy in spawner.ActiveEnemies) enemy.Despawned += _ => despawned++;
            AdvanceUntil(() => spawner.ProjectileCount > 0, "투사체 발사", first);

            spawner.DespawnAll();
            Assert.AreEqual(0, spawner.AliveCount);
            Assert.AreEqual(0, spawner.ProjectileCount);
            Assert.AreEqual(3, despawned);
            Assert.IsEmpty(Events.Killed, "치운 적은 골드를 주지 않는다");
            Advance(3f, spawner);
            Assert.IsEmpty(Player.Hits, "치운 투사체는 맞지 않는다");
        }

        [Test]
        public void Prewarm_MakesEnemiesWithoutShowingThem()
        {
            var spawner = CreateSpawner();
            var prefab = CreateMelee();
            spawner.Prewarm(prefab, 3);
            Assert.AreEqual(0, spawner.AliveCount);
            Assert.IsEmpty(Events.Spawned);
            Assert.AreEqual(3, spawner.transform.childCount);
            foreach (Transform child in spawner.transform) Assert.IsFalse(child.gameObject.activeSelf);

            for (var i = 0; i < 3; i++) spawner.SpawnAt(prefab, Vector3.forward * 20f);
            Assert.AreEqual(3, spawner.transform.childCount, "미리 만든 적을 꺼내 쓴다");
        }

        [Test]
        public void SetDifficulty_ScalesHealthAndDamageOfLaterEnemies()
        {
            var spawner = CreateSpawner();
            var prefab = CreateMelee();
            var before = spawner.Spawn(prefab);
            spawner.SetDifficulty(new EnemyPower(2f, 3f));
            var after = spawner.Spawn(prefab);
            Assert.AreEqual(30f, before.Health.Max, "이미 나온 적은 그대로다");
            Assert.AreEqual(60f, after.Health.Max);

            before.Health.TakeDamage(new DamageInfo(999f));
            AdvanceUntil(() => Player.Hits.Count > 0, "배율이 적용된 적의 타격", after);
            Assert.AreEqual(15f, Player.Hits[0].Amount);
        }

        [Test]
        public void SpawnAt_WithoutPower_FollowsCurrentDifficulty()
        {
            var spawner = CreateSpawner();
            spawner.SetDifficulty(new EnemyPower(2f, 3f), 1f);
            var enemy = spawner.SpawnAt(CreateMelee(), Vector3.forward * 5f);
            Assert.AreEqual(60f, enemy.Health.Max, "직접 소환한 적도 같은 웨이브의 적과 똑같이 강해야 한다");
            Assert.IsFalse(enemy.IsElite, "정예는 무작위로 나오는 적만 된다");
            AdvanceUntil(() => Player.Hits.Count > 0, "타격", enemy);
            Assert.AreEqual(15f, Player.Hits[0].Amount);
        }

        [Test]
        public void Elites_NeverExceedLimit_AndReturnWhenOneFalls()
        {
            var spawner = CreateSpawner(item => item.maxElites = 2);
            var prefab = CreateMelee(data => data.DeathDuration = 5f);
            spawner.SetDifficulty(EnemyPower.Normal, 1f);
            var enemies = new List<Enemy>();
            for (var i = 0; i < 6; i++) enemies.Add(spawner.Spawn(prefab));
            Assert.AreEqual(2, enemies.FindAll(enemy => enemy.IsElite).Count, "가득 차면 보통 적으로 나온다");
            Assert.AreEqual(6, spawner.AliveCount, "정예가 되지 못해도 적은 나온다");

            enemies.Find(enemy => enemy.IsElite).Health.TakeDamage(new DamageInfo(9999f));
            Assert.IsTrue(spawner.Spawn(prefab).IsElite, "쓰러지는 중인 정예는 세지 않는다");
            Assert.IsFalse(spawner.Spawn(prefab).IsElite);
        }

        [Test]
        public void SetDifficulty_AppliesOnTopOfElite()
        {
            var spawner = CreateSpawner(item => item.elite = EliteStats);
            var prefab = CreateMelee();
            spawner.SetDifficulty(new EnemyPower(2f, 3f), 1f);
            var elite = spawner.Spawn(prefab);
            Assert.IsTrue(Events.Spawned[0].Enemy.IsElite, "나타나는 순간 정예인지 알 수 있어야 한다");
            Assert.AreEqual(30f * 2f * 3f, elite.Health.Max);

            spawner.SetDifficulty(new EnemyPower(2f, 3f));
            Assert.IsFalse(spawner.Spawn(prefab).IsElite, "확률을 주지 않으면 나오지 않는다");
        }

        [Test]
        public void OnlyRegularSpawns_BecomeElite()
        {
            var spawner = CreateSpawner();
            var minion = CreateMelee();
            var boss = CreateEnemy(data => data.IsBoss = true);
            boss.gameObject.AddComponent<MinionCaller>().minionPrefab = minion;
            spawner.SetDifficulty(new EnemyPower(2f), 1f);

            var spawned = spawner.SpawnAt(boss, Vector3.forward * 5f, new EnemyPower(4f));
            AdvanceUntil(() => Events.Spawned.Count == 2, "졸개 소환", spawned);
            Assert.IsFalse(spawned.IsElite, "보스는 정예가 되지 않는다");
            Assert.IsFalse(Events.Spawned[1].Enemy.IsElite, "졸개는 정예가 되지 않는다");
            Assert.AreEqual(60f, Events.Spawned[1].Enemy.Health.Max, "졸개에도 구간 배율은 적용된다");
        }

        [Test]
        public void EliteFromPool_ComesBackNormal()
        {
            var spawner = CreateSpawner(item => item.elite = EliteStats);
            var prefab = CreateMelee(data => data.DeathDuration = 0.5f);
            spawner.SetDifficulty(EnemyPower.Normal, 1f);
            var enemy = spawner.Spawn(prefab);
            Assert.IsTrue(enemy.IsElite);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            Advance(0.6f, spawner);

            spawner.SetDifficulty(EnemyPower.Normal);
            Assert.AreSame(enemy, spawner.Spawn(prefab), "풀에서 같은 적을 다시 써야 이 테스트가 의미 있다");
            Assert.IsFalse(enemy.IsElite);
            Assert.AreEqual(Vector3.one, enemy.transform.localScale);
            Assert.AreEqual(0.8f, enemy.BodyWidth, 0.001f);
            Assert.AreEqual(2f, enemy.HeadPosition.y, 0.001f);
            Assert.AreEqual(30f, enemy.Health.Max);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.IsFalse(Events.Killed[1].IsElite);
            Assert.AreEqual(7, Events.Killed[1].Gold, "정예의 골드가 남으면 안 된다");
        }

        [Test]
        public void Cover_OnSpawner_ProtectsPlayerFromMelee()
        {
            var cover = CreateHealth("Cover", 1000f);
            // 체력 스크립트가 자식에 있어도 찾아야 한다.
            var root = CreateObject("Barricade");
            cover.transform.SetParent(root.transform);
            var spawner = CreateSpawner(item => item.cover = root);
            var enemy = spawner.SpawnAt(CreateMelee(), Vector3.forward * 5f);
            AdvanceUntil(() => cover.Hits.Count == 1, "엄폐물 타격", enemy);
            Assert.IsEmpty(Player.Hits);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BadTargetPoint_LogsErrorAndSpawnsNothing(bool missing)
        {
            LogAssert.Expect(LogType.Error, new Regex("Target Point"));
            var spawner = CreateSpawner(item =>
                item.targetPoint = missing ? null : CreateObject("체력 없는 오브젝트").transform);
            Assert.IsNull(spawner.SpawnAt(CreateMelee(), Vector3.forward * 20f));
            Assert.IsNull(spawner.Spawn(CreateMelee()));
            Assert.IsFalse(spawner.IsTargetAlive);
        }

        [Test]
        public void NoSpawnPoints_LogsErrorAndSpawnsNothing()
        {
            LogAssert.Expect(LogType.Error, new Regex("Spawn Points"));
            var spawner = CreateSpawner(item => item.spawnPoints = new Transform[0]);
            Assert.IsNull(spawner.Spawn(CreateMelee()));
        }

        [Test]
        public void EmptySpawnPointEntry_LogsError()
        {
            LogAssert.Expect(LogType.Error, new Regex("Spawn Points"));
            CreateSpawner(item => item.spawnPoints[1] = null);
        }

        [Test]
        public void CoverWithoutHealth_LogsErrorAndPlayerIsHit()
        {
            LogAssert.Expect(LogType.Error, new Regex("Cover"));
            var spawner = CreateSpawner(item => item.cover = CreateObject("체력 없는 상자"));
            var enemy = spawner.SpawnAt(CreateMelee(), Vector3.forward * 5f);
            AdvanceUntil(() => Player.Hits.Count > 0, "플레이어 타격", enemy);
        }
    }
}
