using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>
    /// 보스의 차지, 기절, 분노, 재사용. 편집 모드에서는 Time.deltaTime이 흐르지 않으므로
    /// 차지 시간을 0(바로 끝남)이나 Never(끝나지 않음)로 두고 시험한다.
    /// </summary>
    public sealed class BossTests : EnemyTestBase
    {
        private const float Never = 10000f;

        [Test]
        public void Charge_NotStopped_HitsPlayerOnce()
        {
            var boss = CreateChargeBoss(chargeTime: 0f);
            Fight(boss);
            AdvanceTasks(10);

            Assert.AreEqual(1, Player.Hits.Count, "모으기가 끝나면 한 번 맞는다");
            Assert.AreEqual(12f * 6f, Player.Hits[0].Amount, 0.01f);
            Assert.IsFalse(Controller(boss).IsStunned);
            CollectionAssert.AreEqual(new[] { BossMoment.ChargeStarted }, Events.Moments);
            foreach (var weakPoint in boss.WeakPoints) Assert.IsFalse(weakPoint.IsAlive, "끝나면 약점을 닫는다");
        }

        [Test]
        public void Charge_AllWeakPointsBroken_StunsBossAndPlayerIsSafe()
        {
            var boss = CreateChargeBoss(chargeTime: Never);
            var controller = Controller(boss);
            foreach (var weakPoint in boss.GetComponentsInChildren<EnemyWeakPoint>())
                Assert.IsFalse(weakPoint.IsAlive);
            Fight(boss);
            foreach (var weakPoint in boss.WeakPoints) Assert.IsTrue(weakPoint.IsAlive, "모으는 동안 약점이 열린다");
            Assert.Greater(controller.CastRatio, 0f, "남은 시간을 화면에 보여줄 수 있어야 한다");

            Break(boss.WeakPoints[0]);
            AdvanceTasks(5);
            Assert.IsNotNull(controller.CurrentPattern, "하나라도 남으면 계속 모은다");
            Assert.IsFalse(controller.IsStunned);

            Break(boss.WeakPoints[1]);
            AdvanceTasks();
            Assert.IsTrue(controller.IsStunned);
            Assert.IsNull(controller.CurrentPattern);
            Assert.AreEqual(0f, controller.CastRatio);
            CollectionAssert.AreEqual(new[] { BossMoment.ChargeStarted, BossMoment.ChargeStopped }, Events.Moments);

            AdvanceTasks();
            Assert.IsFalse(controller.IsStunned, "기절 시간이 지나면 깨어난다");
            Assert.IsEmpty(Player.Hits);
        }

        [Test]
        public void Charge_DeletedWeakPoint_IsIgnored()
        {
            var boss = CreateChargeBoss(chargeTime: Never);
            Object.DestroyImmediate(boss.GetComponentInChildren<EnemyWeakPoint>().gameObject);
            Fight(boss);
            Assert.AreEqual(1, boss.WeakPoints.Count);

            Break(boss.WeakPoints[0]);
            AdvanceTasks();
            Assert.IsTrue(Controller(boss).IsStunned, "남은 약점만 모두 부수면 멈춘다");
        }

        [Test]
        public void Charge_EveryWeakPointDeleted_StillFinishes()
        {
            var boss = CreateChargeBoss(chargeTime: 0f);
            foreach (var weakPoint in boss.GetComponentsInChildren<EnemyWeakPoint>())
                Object.DestroyImmediate(weakPoint.gameObject);
            Fight(boss);
            AdvanceTasks(10);
            Assert.AreEqual(1, Player.Hits.Count);
            Assert.IsFalse(Controller(boss).IsStunned, "부술 약점이 없는데 저지당하면 안 된다");
        }

        [Test]
        public void Death_CancelsChargeBeforeItHits()
        {
            var boss = CreateChargeBoss(chargeTime: 0f);
            Fight(boss);
            Assert.IsNotNull(Controller(boss).CurrentPattern, "파동이 나가기 직전이어야 한다");
            boss.Health.TakeDamage(new DamageInfo(99999f));

            Assert.IsNull(Controller(boss).CurrentPattern);
            AdvanceTasks(10);
            Assert.IsEmpty(Player.Hits, "죽은 보스의 공격은 맞지 않는다");
            Assert.AreEqual(1, Events.Killed.Count);
        }

        [Test]
        public void PlayerDown_BossStopsChargingAndCelebrates()
        {
            var boss = CreateChargeBoss(chargeTime: 0f);
            Fight(boss);
            Player.health = 0f;
            boss.Tick(Frame);
            AdvanceTasks(10);
            Assert.AreEqual(EnemyState.Celebrating, boss.State);
            Assert.IsNull(Controller(boss).CurrentPattern);
            Assert.IsEmpty(Player.Hits);
        }

        [Test]
        public void Enrage_HappensOnceAtHalfHealth()
        {
            var boss = CreateScriptedBoss(out _);
            Fight(boss);
            boss.Health.TakeDamage(new DamageInfo(499f));
            boss.Tick(Frame);
            Assert.IsFalse(Controller(boss).IsEnraged, "체력이 절반보다 많으면 분노하지 않는다");

            boss.Health.TakeDamage(new DamageInfo(1f));
            boss.Tick(Frame);
            Assert.IsTrue(Controller(boss).IsEnraged);

            for (var i = 0; i < 20; i++)
            {
                boss.Health.TakeDamage(new DamageInfo(10f));
                boss.Tick(Frame);
            }
            CollectionAssert.AreEqual(new[] { BossMoment.Enraged }, Events.Moments, "분노는 한 번만 알린다");
        }

        [Test]
        public void Enrage_SpeedsUpFollowingPatterns()
        {
            var boss = CreateScriptedBoss(out var pattern);
            Fight(boss);
            pattern.Finish(true);
            AdvanceTasks();
            CollectionAssert.AreEqual(new[] { 1f, 1f }, pattern.Speeds, "쉬고 나서 패턴을 되풀이한다");

            boss.Health.TakeDamage(new DamageInfo(600f));
            boss.Tick(Frame);
            pattern.Finish(true);
            AdvanceTasks();
            Assert.AreEqual(3, pattern.Speeds.Count);
            Assert.Greater(pattern.Speeds[2], 1f, "분노하면 빨라진다");
        }

        [Test]
        public void EmptyPatternSlot_IsSkipped()
        {
            var boss = CreateScriptedBoss(out var pattern);
            Controller(boss).patterns = new BossPattern[] { null, pattern };
            Fight(boss);
            Assert.AreSame(pattern, Controller(boss).CurrentPattern);
        }

        [Test]
        public void PooledBoss_ComesBackWithoutLeftoverCharge()
        {
            var spawner = CreateSpawner();
            var prefab = CreateChargeBoss(chargeTime: Never);
            var boss = SpawnAndFight(spawner, prefab);
            boss.Health.TakeDamage(new DamageInfo(100f));
            Break(boss.WeakPoints[0]);
            AdvanceTasks(3);
            spawner.DespawnAll();

            var again = spawner.SpawnAt(prefab, Vector3.forward * 5f);
            var controller = Controller(again);
            Assert.AreSame(boss, again, "풀에서 같은 보스를 다시 써야 이 테스트가 의미 있다");
            Assert.AreEqual(1000f, again.Health.Current);
            Assert.IsNull(controller.CurrentPattern);
            Assert.AreEqual(0f, controller.CastRatio);
            foreach (var weakPoint in again.WeakPoints)
            {
                Assert.IsFalse(weakPoint.IsBroken, "부서졌던 약점이 되살아난다");
                Assert.IsFalse(weakPoint.IsAlive, "약점은 다시 모을 때까지 닫혀 있다");
            }
            AdvanceTasks(10);
            Assert.IsNull(controller.CurrentPattern, "지난번 패턴이 이어지면 안 된다");

            Fight(again);
            Break(again.WeakPoints[0]);
            AdvanceTasks();
            Assert.IsFalse(controller.IsStunned, "지난번에 부순 약점이 세어지면 안 된다");
            Break(again.WeakPoints[1]);
            AdvanceTasks();
            Assert.IsTrue(controller.IsStunned);
        }

        [Test]
        public void PooledBoss_ComesBackAwake()
        {
            var spawner = CreateSpawner();
            var prefab = CreateChargeBoss(chargeTime: Never);
            Set(prefab.GetComponent<BossController>(), "stunTime", Never);
            var boss = SpawnAndFight(spawner, prefab);
            foreach (var weakPoint in boss.WeakPoints) Break(weakPoint);
            AdvanceTasks();
            Assert.IsTrue(Controller(boss).IsStunned);

            spawner.DespawnAll();
            Assert.IsFalse(Controller(boss).IsStunned);
            Assert.AreSame(boss, spawner.SpawnAt(prefab, Vector3.forward * 5f));
            Assert.IsFalse(Controller(boss).IsStunned);
        }

        [Test]
        public void PooledBoss_ComesBackCalm()
        {
            var spawner = CreateSpawner();
            var prefab = CreateScriptedBoss(out _);
            var boss = SpawnAndFight(spawner, prefab);
            boss.Health.TakeDamage(new DamageInfo(600f));
            boss.Tick(Frame);
            Assert.IsTrue(Controller(boss).IsEnraged);

            spawner.DespawnAll();
            Assert.AreSame(boss, spawner.SpawnAt(prefab, Vector3.forward * 5f));
            Assert.IsFalse(Controller(boss).IsEnraged, "걸어오는 동안 체력바가 분노한 색으로 보인다");
        }

        [Test]
        public void Summon_CallsMinionsSideBySide()
        {
            var called = new List<Vector3>();
            var boss = CreateBoss();
            var summon = boss.gameObject.AddComponent<SummonPattern>();
            summon.minionPrefab = CreateMelee();
            Set(summon, "count", 3);
            Set(summon, "spacing", 2.5f);
            Controller(boss).patterns = new BossPattern[] { summon };
            boss.transform.SetPositionAndRotation(Vector3.forward * 5f, Quaternion.LookRotation(Vector3.back));
            EnableLifecycle(boss);
            boss.Spawn(CreateContext(summon: (prefab, position) =>
            {
                Assert.AreSame(summon.minionPrefab, prefab);
                called.Add(position);
            }));
            Fight(boss);
            AdvanceTasks(10);

            Assert.AreEqual(3, called.Count, "한 번 외칠 때 정한 수만큼 나온다");
            Assert.AreEqual(2.5f, Vector3.Distance(called[0], called[1]), 0.01f);
            Assert.AreEqual(2.5f, Vector3.Distance(called[1], called[2]), 0.01f);
        }

        [Test]
        public void Barrage_EveryShotHitsUnlessShotDown()
        {
            var boss = CreateBoss();
            var barrage = boss.gameObject.AddComponent<BarragePattern>();
            barrage.projectilePrefab = CreateProjectile();
            barrage.muzzle = CreateChild(boss.transform, "Muzzle");
            Set(barrage, "waves", 2);
            Set(barrage, "shotsPerWave", 4);
            Set(barrage, "waveInterval", 0f);
            Set(barrage, "damageScale", 0.5f);
            Controller(boss).patterns = new BossPattern[] { barrage };
            Spawn(boss, 5f);
            Fight(boss);
            AdvanceTasks(10);
            Assert.AreEqual(8, Events.Fired.Count);

            Events.Fired[0].TakeDamage(new DamageInfo(1f));
            Advance(5f);
            Assert.AreEqual(7, Player.Hits.Count, "격추한 한 발만 빠지고 모두 맞는다");
            Assert.AreEqual(6f, Player.Hits[0].Amount, 0.01f);
        }

        /// <summary>체력 1000, 공격력 12. 등장, 예고, 쉬는 시간이 없어 시험하는 패턴만 남는다.</summary>
        private Enemy CreateBoss()
        {
            var enemy = CreateEnemy(data =>
            {
                data.MaxHealth = 1000f;
                data.Damage = 12f;
                data.AttackRange = 5f;
                data.SpawnDuration = 0f;
                data.TelegraphTime = 0f;
            });
            enemy.gameObject.AddComponent<EnemyView>().visual = CreateChild(enemy.transform, "Visual");
            var controller = enemy.gameObject.AddComponent<BossController>();
            Set(controller, "restTime", 0f);
            Set(controller, "stunTime", 0f);
            return enemy;
        }

        private Enemy CreateChargeBoss(float chargeTime)
        {
            var enemy = CreateBoss();
            var charge = enemy.gameObject.AddComponent<ChargePattern>();
            charge.weakPoints = new[]
            {
                AddWeakPoint(enemy, false, 10f),
                AddWeakPoint(enemy, false, 10f),
            };
            Set(charge, "chargeTime", chargeTime);
            Set(charge, "damageScale", 6f);
            var controller = Controller(enemy);
            controller.patterns = new BossPattern[] { charge };
            // 한 번만 모으게 해 맞은 횟수를 셀 수 있게 한다.
            Set(controller, "restTime", Never);
            return enemy;
        }

        private Enemy CreateScriptedBoss(out ScriptedPattern pattern)
        {
            var enemy = CreateBoss();
            pattern = enemy.gameObject.AddComponent<ScriptedPattern>();
            Controller(enemy).patterns = new BossPattern[] { pattern };
            return enemy;
        }

        private static BossController Controller(Enemy boss) => boss.GetComponent<BossController>();

        /// <summary>등장하지 않았으면 등장시키고, 자리에 도착해 첫 패턴을 시작할 때까지 진행한다.</summary>
        private void Fight(Enemy boss)
        {
            if (boss.State == EnemyState.Inactive) Spawn(boss, 5f);
            AdvanceUntil(() => boss.State == EnemyState.Attacking, "보스가 첫 패턴을 시작", boss);
        }

        private Enemy SpawnAndFight(EnemySpawner spawner, Enemy prefab)
        {
            var boss = spawner.SpawnAt(prefab, Vector3.forward * 5f);
            Fight(boss);
            return boss;
        }

        private static void Break(EnemyWeakPoint weakPoint)
        {
            weakPoint.TakeDamage(new DamageInfo(weakPoint.breakHealth));
            Assert.IsTrue(weakPoint.IsBroken, "열려 있는 약점이어야 부술 수 있다");
        }
    }
}
