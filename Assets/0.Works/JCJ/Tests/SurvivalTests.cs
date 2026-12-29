using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JCJ.Tests
{
    /// <summary>웨이브 진행, 보스 등장, 승패, 재시작.</summary>
    public sealed class SurvivalTests : EnemyTestBase
    {
        // 정기 스폰이 끼어들지 않게 하는 간격.
        private const float Never = 10000f;

        private readonly List<int> waves = new List<int>();
        private readonly List<Enemy> bosses = new List<Enemy>();
        private SurvivalConfig config;
        private EnemySpawner spawner;
        private SurvivalDirector director;
        private Enemy minion;
        private int cleared;
        private int failed;

        [SetUp]
        public void SetUp()
        {
            waves.Clear();
            bosses.Clear();
            cleared = failed = 0;
            spawner = CreateSpawner();
            minion = CreateMelee();
            config = Track(ScriptableObject.CreateInstance<SurvivalConfig>());
            config.Duration = 60f;
            config.RestTime = 0f;
            config.WaveRestTime = 0f;
            config.bosses = new[]
            {
                new SurvivalConfig.BossSpawn
                {
                    time = 30f,
                    prefab = CreateMelee(data =>
                    {
                        data.MaxHealth = 1000f;
                        data.IsBoss = true;
                    }),
                },
            };
            // 순서를 섞어 두어도 시작 시각대로 진행해야 한다.
            config.phases = new[] { Wave(20f), Wave(0f), Wave(10f) };
            director = CreateObject("Director").AddComponent<SurvivalDirector>();
            director.config = config;
            director.spawner = spawner;
            director.WaveChanged += waves.Add;
            director.BossSpawned += bosses.Add;
            director.Cleared += () => cleared++;
            director.Failed += () => failed++;
            director.Begin();
        }

        [Test]
        public void Waves_ComeInOrderAndAreAnnouncedOnce()
        {
            Run(9.9f);
            CollectionAssert.AreEqual(new[] { 1 }, waves);
            KillMinions();
            Run(0.2f);
            CollectionAssert.AreEqual(new[] { 1, 2 }, waves, "남은 적을 쓰러뜨리면 다음 구간이 시작된다");
            KillMinions();
            Run(9.8f);
            KillMinions();
            Run(0.3f);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, waves);
            Assert.AreEqual(3, director.Wave);
        }

        [Test]
        public void OpeningGroup_AppearsAtOnceWithTheNewWaveStrength()
        {
            config.HealthScale = 1.5f;
            config.phases[2].openingCount = 5;
            config.phases[2].healthMultiplier = 2f;
            Run(9.9f);
            KillMinions();
            var before = Events.Spawned.Count;
            Run(0.2f);
            Assert.AreEqual(before + 5, Events.Spawned.Count, "구간이 시작될 때 5마리가 한꺼번에 나온다");
            for (var i = before; i < Events.Spawned.Count; i++)
                Assert.AreEqual(30f * 2f * 1.5f, Events.Spawned[i].Enemy.Health.Max, 0.01f, "새 구간의 배율이 적용된다");
            Run(5f);
            Assert.AreEqual(before + 5, Events.Spawned.Count, "묶음은 한 번만 나온다");
        }

        [Test]
        public void RegularSpawns_FollowInterval()
        {
            config.phases[1].spawnInterval = 2f;
            Run(9f);
            Assert.AreEqual(5, Events.Spawned.Count, "0, 2, 4, 6, 8초에 나온다");
        }

        [Test]
        public void Boss_IsWarnedThreeSecondsBeforeArrivingExactlyOnce()
        {
            config.HealthScale = 2f;
            config.phases[0].healthMultiplier = 5f;
            Run(9.9f);
            KillMinions();
            Run(10f);
            KillMinions();
            Run(7f);
            Assert.IsEmpty(Events.Moments);
            Run(0.2f);
            CollectionAssert.AreEqual(new[] { BossMoment.Incoming }, Events.Moments);
            Run(2.8f);
            Assert.IsEmpty(bosses, "경고하고 3초 뒤에 나온다");
            Run(0.3f);
            Assert.AreEqual(1, bosses.Count);
            Assert.AreEqual(spawner.spawnPoints[1].position, bosses[0].transform.position, "가운데 지점에 떨어진다");
            Assert.AreEqual(2000f, bosses[0].Health.Max, "보스에는 구간 배율을 곱하지 않는다");

            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(20f);
            Assert.AreEqual(1, bosses.Count, "쓰러뜨린 보스가 또 나오면 안 된다");
            Assert.AreEqual(1, Events.Moments.Count);
        }

        [Test]
        public void Boss_WarningIsNeverSkipped()
        {
            Run(1f);
            KillMinions();
            director.SkipTo(config.BossTime);
            Run(2.8f);
            CollectionAssert.AreEqual(new[] { BossMoment.Incoming }, Events.Moments);
            Assert.IsEmpty(bosses, "시간을 건너뛰어도 경고 없이 나오지 않는다");
            Run(0.5f);
            Assert.AreEqual(1, bosses.Count);
        }

        [Test]
        public void NextBoss_WaitsUntilThePreviousFalls()
        {
            var second = CreateMelee(data =>
            {
                data.MaxHealth = 800f;
                data.IsBoss = true;
            });
            config.bosses = new[]
            {
                config.bosses[0],
                new SurvivalConfig.BossSpawn { time = 40f, prefab = second },
            };
            director.Begin();
            RunUntilBoss();
            Assert.AreEqual(1, bosses.Count);
            Run(10f);
            Assert.AreEqual(1, bosses.Count, "앞 보스가 살아 있으면 다음이 나오지 않는다");
            Assert.AreEqual(1, Events.Moments.Count, "앞 보스가 살아 있으면 다음을 경고하지 않는다");

            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(Frame);
            Assert.AreEqual(1, Events.Moments.Count, "보스전 동안 시간이 멈춰 다음 경고가 바로 오지 않는다");
            Run(7f);
            CollectionAssert.AreEqual(new[] { BossMoment.Incoming, BossMoment.Incoming }, Events.Moments);
            Run(2.8f);
            Assert.AreEqual(1, bosses.Count, "경고하고 3초 뒤에 다음이 나온다");
            Run(0.4f);
            Assert.AreEqual(2, bosses.Count);
            Assert.AreSame(second.Data, bosses[1].Data);
        }

        [Test]
        public void BossProgress_FollowsTheNextBossTime()
        {
            config.bosses = new[]
            {
                config.bosses[0],
                new SurvivalConfig.BossSpawn
                {
                    time = 40f,
                    prefab = CreateMelee(data => data.IsBoss = true),
                },
            };
            director.Begin();
            Run(9.9f);
            KillMinions();
            Run(10.1f);
            Assert.AreEqual(20f / 30f, director.BossProgress, 0.02f);
            KillMinions();
            Run(13.5f);
            Assert.AreEqual(1, bosses.Count);
            Assert.AreEqual(director.Elapsed / 40f, director.BossProgress, 0.02f, "첫 보스가 나온 뒤에는 다음 보스 시각을 본다");
            Assert.Less(director.BossProgress, 33.5f / 40f, "보스전 동안에는 진행도도 멈춘다");
            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(10.5f);
            Assert.AreEqual(2, bosses.Count);
            Assert.AreEqual(1f, director.BossProgress, "마지막이 나온 뒤에는 1이다");
        }

        [Test]
        public void BossKill_DoesNotEndTheGame()
        {
            config.bosses = new[]
            {
                config.bosses[0],
                new SurvivalConfig.BossSpawn
                {
                    time = 40f,
                    prefab = CreateMelee(data => data.IsBoss = true),
                },
            };
            director.Begin();
            Assert.Less(director.BossProgress, 1f);
            RunUntilBoss();
            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(1f);
            Assert.AreEqual(SurvivalState.Running, director.State, "앞 보스를 잡아도 협회장이 남아 있으면 계속한다");
            Assert.AreEqual(0, cleared);
        }

        [Test]
        public void PlayerDownAsLastBossFalls_IsDefeatOnly()
        {
            RunUntilBoss();
            Assert.AreEqual(1, bosses.Count);
            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Player.health = 0f;
            Run(1f);
            Assert.AreEqual(1, failed);
            Assert.AreEqual(0, cleared, "승리와 패배를 함께 알리면 결과 화면이 둘 뜬다");
        }

        [Test]
        public void EliteChance_StartsWithItsOwnWave()
        {
            spawner.elite = EliteStats;
            config.phases[1].openingCount = 1;
            config.phases[2].openingCount = 1;
            config.phases[2].healthMultiplier = 2f;
            config.phases[2].eliteChance = 1f;
            Run(9.9f);
            Assert.IsFalse(Events.Spawned.Exists(info => info.Enemy.IsElite));
            foreach (var enemy in spawner.ActiveEnemies)
                if (enemy.IsAlive) enemy.Health.TakeDamage(new DamageInfo(99999f));
            Run(0.2f);
            var elite = Events.Spawned[Events.Spawned.Count - 1].Enemy;
            Assert.IsTrue(elite.IsElite);
            Assert.AreEqual(30f * 2f * 3f, elite.Health.Max, 0.01f);
        }

        [Test]
        public void Cleared_RemainingEnemiesRetreatWithoutGold()
        {
            RunUntilBoss();
            Assert.AreEqual(1, bosses.Count);
            var shooter = spawner.SpawnAt(CreateShooter(), Vector3.forward * 8f);
            var walker = spawner.SpawnAt(minion, Vector3.forward * 20f);
            AdvanceUntil(() => spawner.ProjectileCount > 0, "투사체 발사", shooter, walker);

            var killedBefore = Events.Killed.Count;
            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(Frame);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual(SurvivalState.Cleared, director.State);
            Assert.AreEqual(0f, director.Remaining);
            Assert.AreEqual(0, spawner.ProjectileCount, "날아오던 투사체도 사라진다");
            Assert.AreEqual(EnemyState.Retreating, shooter.State);
            Assert.AreEqual(EnemyState.Retreating, walker.State);

            var from = DistanceToPlayer(walker);
            Advance(1f, spawner);
            Assert.Greater(DistanceToPlayer(walker), from + 1f, "플레이어에게서 멀어진다");
            walker.Health.TakeDamage(new DamageInfo(999f));
            Advance(3f, spawner);
            Assert.AreEqual(0, spawner.AliveCount, "물러난 적은 사라진다");
            Assert.AreEqual(killedBefore + 1, Events.Killed.Count, "물러난 적은 골드를 주지 않는다");
            Assert.IsTrue(Events.Killed[Events.Killed.Count - 1].Data.IsBoss);
            Assert.IsEmpty(Player.Hits);

            var spawned = Events.Spawned.Count;
            Run(10f);
            Assert.AreEqual(1, cleared, "승리는 한 번만 알린다");
            Assert.AreEqual(spawned, Events.Spawned.Count, "끝난 뒤에는 더 나오지 않는다");
        }

        [Test]
        public void PlayerDown_FailsOnceAndStopsSpawning()
        {
            config.phases[1].spawnInterval = 1f;
            Run(3f);
            Player.health = 0f;
            Run(Frame);
            Assert.AreEqual(1, failed);
            Assert.AreEqual(SurvivalState.Failed, director.State);

            var spawned = Events.Spawned.Count;
            Run(70f);
            Assert.AreEqual(1, failed, "패배는 한 번만 알린다");
            Assert.AreEqual(0, cleared, "진 뒤에 시간이 지나도 이기지 않는다");
            Assert.AreEqual(spawned, Events.Spawned.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Begin_AfterEnding_StartsOver(bool win)
        {
            RunUntilBoss();
            Assert.AreEqual(1, bosses.Count);
            if (win) bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            else Player.health = 0f;
            Run(Frame);
            Assert.AreEqual(win ? SurvivalState.Cleared : SurvivalState.Failed, director.State);

            Player.health = 1000f;
            waves.Clear();
            bosses.Clear();
            Events.Moments.Clear();
            director.Begin();
            Assert.AreEqual(SurvivalState.Running, director.State);
            Assert.AreEqual(0f, director.Elapsed);
            Assert.AreEqual(0, spawner.AliveCount, "지난 판의 적을 치운다");

            RunUntilBoss();
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, waves, "첫 웨이브부터 다시 알린다");
            CollectionAssert.AreEqual(new[] { BossMoment.Incoming }, Events.Moments);
            Assert.AreEqual(1, bosses.Count, "보스도 다시 나온다");
        }

        [Test]
        public void Start_PreparesPoolAndBegins()
        {
            var another = CreateObject("Another").AddComponent<SurvivalDirector>();
            another.config = config;
            another.spawner = spawner;
            EnableLifecycle(another);
            another.SendMessage("Start");
            Assert.AreEqual(SurvivalState.Running, another.State);
            Assert.AreEqual(0, spawner.AliveCount);
            Assert.AreEqual(6 + 1, spawner.transform.childCount,
                "전투 중에 끊기지 않도록 졸개 6마리와 보스를 미리 만든다");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MissingLink_LogsErrorInsteadOfCrashing(bool withConfig)
        {
            LogAssert.Expect(LogType.Error, new Regex("Config와 Spawner"));
            var another = CreateObject("Another").AddComponent<SurvivalDirector>();
            if (withConfig) another.config = config;
            else another.spawner = spawner;
            EnableLifecycle(another);
            another.SendMessage("Start");
            another.Tick(Frame);
            Assert.AreEqual(SurvivalState.Idle, another.State);
        }

        [Test]
        public void PhaseAt_PicksLatestStartedPhase()
        {
            Assert.AreSame(config.phases[1], config.PhaseAt(9.9f));
            Assert.AreSame(config.phases[2], config.PhaseAt(10f));
            Assert.AreSame(config.phases[0], config.PhaseAt(999f));
            Assert.IsNull(config.PhaseAt(-1f));
        }

        [Test]
        public void Pick_FollowsWeightsAndSkipsUnusableEntries()
        {
            var other = CreateMelee();
            var phase = new SurvivalConfig.Phase
            {
                entries = new[]
                {
                    new SurvivalConfig.Entry { prefab = CreateMelee(), weight = 0f },
                    new SurvivalConfig.Entry { prefab = minion, weight = 1f },
                    new SurvivalConfig.Entry { prefab = other, weight = 3f },
                },
            };
            Assert.AreSame(minion, phase.Pick(0f));
            Assert.AreSame(minion, phase.Pick(0.24f));
            Assert.AreSame(other, phase.Pick(0.26f));
            Assert.AreSame(other, phase.Pick(1f));
            Assert.IsNull(new SurvivalConfig.Phase().Pick(0.5f), "나올 적이 없는 구간도 오류 없이 넘어간다");
        }

        [Test]
        public void BossFight_FreezesElapsedUntilTheBossFalls()
        {
            RunUntilBoss();
            Assert.AreEqual(1, bosses.Count);
            var frozen = director.Elapsed;
            Run(8f);
            Assert.AreEqual(frozen, director.Elapsed, 0.001f, "보스가 살아 있는 동안에는 시간이 가지 않는다");
            Assert.AreEqual(1, bosses.Count);

            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(Frame);
            Assert.AreEqual(SurvivalState.Cleared, director.State);
        }

        [Test]
        public void LateBossKill_DoesNotSkipTheNextWarning()
        {
            config.RestTime = 6f;
            config.bosses = new[]
            {
                config.bosses[0],
                new SurvivalConfig.BossSpawn
                {
                    time = 40f,
                    prefab = CreateMelee(data =>
                    {
                        data.MaxHealth = 800f;
                        data.IsBoss = true;
                    }),
                },
            };
            director.Begin();
            director.SkipTo(config.BossTime);
            Run(6.2f);
            Run(3.2f);
            Assert.AreEqual(1, bosses.Count);
            var frozen = director.Elapsed;
            Run(20f);
            Assert.AreEqual(1, bosses.Count, "앞 보스가 살아 있으면 다음 시각이 지나도 나오지 않는다");
            Assert.AreEqual(frozen, director.Elapsed, 0.001f);

            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(Frame);
            Assert.IsTrue(director.IsResting);
            Assert.AreEqual(1, Events.Moments.Count, "잡자마자 다음 보스를 경고하지 않는다");
            Run(6.2f);
            Assert.IsFalse(director.IsResting);
            Assert.AreEqual(1, bosses.Count, "휴식이 끝나도 다음 보스가 바로 나오지 않는다");
            Assert.AreEqual(1, Events.Moments.Count, "휴식이 끝나도 다음 보스 시각 전에는 경고하지 않는다");
            Run(Mathf.Max(0f, config.bosses[1].time - 3f - director.Elapsed) + Frame);
            CollectionAssert.AreEqual(new[] { BossMoment.Incoming, BossMoment.Incoming }, Events.Moments);
            Run(2.8f);
            Assert.AreEqual(1, bosses.Count, "휴식이 끝난 뒤에도 경고 3초를 지킨다");
            Run(0.4f);
            Assert.AreEqual(2, bosses.Count);
        }

        [Test]
        public void WaveChange_WaitsUntilRemainingEnemiesFall()
        {
            director.Begin();
            Run(1f);
            var walker = spawner.SpawnAt(minion, Vector3.forward * 12f);
            var announced = waves.Count;
            Run(9.1f);
            Assert.IsTrue(director.IsHoldingWave);
            Assert.IsFalse(director.IsResting);
            Assert.AreEqual(1, director.Wave, "남은 적을 쓰러뜨리기 전에는 다음 웨이브가 아니다");
            Assert.AreEqual(announced, waves.Count);
            Assert.AreNotEqual(EnemyState.Retreating, walker.State, "웨이브가 끝나도 물러나지 않는다");
            Assert.IsTrue(walker.IsAlive);
            var frozen = director.Elapsed;
            var spawned = Events.Spawned.Count;
            Run(3f);
            Assert.AreEqual(frozen, director.Elapsed, 0.001f, "남은 적이 있는 동안에는 시간이 가지 않는다");
            Assert.AreEqual(spawned, Events.Spawned.Count, "남은 적이 있는 동안에는 더 나오지 않는다");
            config.WaveRestTime = 5f;
            KillMinions();
            Run(Frame);
            Assert.IsFalse(director.IsHoldingWave);
            Assert.IsTrue(director.IsResting);
            Assert.AreEqual(1, director.Wave, "휴식 중에는 다음 웨이브가 아니다");
            Run(5.2f);
            Assert.IsFalse(director.IsResting);
            Assert.AreEqual(2, director.Wave);
            CollectionAssert.AreEqual(new[] { 1, 2 }, waves);
        }

        [Test]
        public void WaveEnd_PaysMoreGoldEachTime()
        {
            config.waveGold = 10;
            config.waveGoldStep = 2.5f;
            var rewards = new List<int>();
            director.WaveRewarded += rewards.Add;
            for (var i = 0; i < 2; i++)
            {
                Run(10.1f);
                KillMinions();
                Run(Frame);
            }
            CollectionAssert.AreEqual(new[] { 10, 12 }, rewards, "소수는 버린다");
        }

        [Test]
        public void BossKill_RetreatsMinionsWithoutGold()
        {
            config.RestTime = 6f;
            config.bosses = new[]
            {
                config.bosses[0],
                new SurvivalConfig.BossSpawn
                {
                    time = 50f,
                    prefab = CreateMelee(data => data.IsBoss = true),
                },
            };
            director.Begin();
            director.SkipTo(config.BossTime);
            Run(6.2f);
            Run(3.2f);
            Assert.AreEqual(1, bosses.Count);
            var walker = spawner.SpawnAt(minion, Vector3.forward * 12f);
            var rewarded = false;
            director.WaveRewarded += _ => rewarded = true;
            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(Frame);
            Assert.IsTrue(director.IsResting);
            Assert.IsFalse(rewarded, "보스를 잡고 쉴 때는 웨이브가 끝난 것이 아니다");
            Assert.AreEqual(EnemyState.Retreating, walker.State);
            Assert.AreEqual(1, Events.Killed.Count, "보스만 골드를 준다");
            Assert.AreEqual(SurvivalState.Running, director.State);
        }

        [Test]
        public void LastBoss_ClearsAfterRest()
        {
            config.RestTime = 6f;
            director.Begin();
            director.SkipTo(config.BossTime);
            Run(6.2f);
            Run(3.2f);
            Assert.AreEqual(1, bosses.Count);
            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(Frame);
            Assert.AreEqual(SurvivalState.Running, director.State, "휴식이 끝나야 이긴다");
            Assert.AreEqual(0, cleared);
            Run(6.2f);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual(SurvivalState.Cleared, director.State);
        }

        [Test]
        public void Endless_KeepsGoingAfterTheLastBoss()
        {
            config.Duration = 0f;
            config.RestTime = 6f;
            config.endless.waveLength = 10f;
            config.endless.bossInterval = 40f;
            config.endless.bossHealth = 2f;
            director.Begin();
            RunUntilBoss();
            Assert.AreEqual(1, bosses.Count);
            bosses[0].Health.TakeDamage(new DamageInfo(99999f));
            Run(Frame);
            Assert.IsTrue(director.IsResting, "끝이 없는 판에서도 보스를 잡으면 쉰다");
            for (var i = 0; i < 60 && bosses.Count < 2; i++)
            {
                KillMinions();
                Run(1f);
            }
            Assert.AreEqual(0, cleared, "마지막 보스를 잡아도 끝나지 않는다");
            Assert.AreEqual(SurvivalState.Running, director.State);
            Assert.Greater(director.Wave, 3, "정해 둔 구간이 끝나도 웨이브가 이어진다");
            Assert.AreEqual(2, bosses.Count, "보스가 되돌아온다");
            Assert.AreEqual(2000f, bosses[1].Health.Max, 0.1f, "한 바퀴 돌면 강해진다");
        }

        private SurvivalConfig.Phase Wave(float start) => new SurvivalConfig.Phase
        {
            startTime = start,
            spawnInterval = Never,
            entries = new[] { new SurvivalConfig.Entry { prefab = minion, weight = 1f } },
        };

        private void Run(float seconds)
        {
            for (var i = Mathf.RoundToInt(seconds / Frame); i > 0; i--) director.Tick(Frame);
        }

        private void RunUntilBoss()
        {
            Run(9.9f);
            KillMinions();
            Run(10.1f);
            KillMinions();
            Run(13.5f);
        }

        private void KillMinions()
        {
            foreach (var enemy in new List<Enemy>(spawner.ActiveEnemies))
                if (enemy.IsAlive && !enemy.Data.IsBoss)
                    enemy.Health.TakeDamage(new DamageInfo(99999f));
        }
    }
}
