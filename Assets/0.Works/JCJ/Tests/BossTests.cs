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

            var staggers = 0;
            EnemyEvents.GroundShaken += info => staggers += info.Kind == GroundShakeKind.Stagger ? 1 : 0;
            Break(boss.WeakPoints[1]);
            AdvanceTasks();
            Assert.IsTrue(controller.IsStunned);
            Assert.AreEqual(1, staggers, "그로기에 빠지는 순간 화면이 한 번 흔들린다");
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
        public void EmptyEnragedList_DoesNotEnrage()
        {
            var boss = CreateScriptedBoss(out _);
            Fight(boss);
            boss.Health.TakeDamage(new DamageInfo(600f));
            boss.Tick(Frame);
            Assert.IsFalse(Controller(boss).IsEnraged, "분노 패턴이 없으면 페이즈가 바뀌지 않는다");
            Assert.IsEmpty(Events.Moments);
        }

        [Test]
        public void Enrage_HappensOnceAtHalfHealth()
        {
            var boss = CreateScriptedBoss(out _);
            AddEnragedPattern(boss);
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
        public void Enrage_WaitsUntilBossWakesUp()
        {
            var boss = CreateScriptedBoss(out var pattern);
            AddEnragedPattern(boss);
            Fight(boss);
            pattern.Finish(false);
            Assert.IsTrue(Controller(boss).IsStunned);
            boss.Health.TakeDamage(new DamageInfo(600f));
            boss.Tick(Frame);
            Assert.IsFalse(Controller(boss).IsEnraged, "기절한 동안에는 분노 신호가 겹치지 않는다");

            AdvanceTasks();
            Assert.IsFalse(Controller(boss).IsStunned);
            boss.Tick(Frame);
            Assert.IsTrue(Controller(boss).IsEnraged, "깨어나면 바로 분노한다");
        }

        [Test]
        public void Warning_ShowsOnlyWhileTelegraphing()
        {
            var boss = CreateBarrageBoss(out var barrage, waves: 1, shotsPerWave: 1);
            barrage.warning = "야!";
            boss.Data.TelegraphTime = Never;
            Assert.AreEqual("", Controller(boss).Warning);
            Fight(boss);
            Assert.AreEqual("야!", Controller(boss).Warning);

            boss.Health.TakeDamage(new DamageInfo(99999f));
            Assert.AreEqual("", barrage.Warning, "풀에서 다시 나온 보스에 지난 문구가 남으면 안 된다");
        }

        [Test]
        public void Enrage_SpeedsUpFollowingPatterns()
        {
            var boss = CreateScriptedBoss(out var pattern);
            var enraged = AddEnragedPattern(boss);
            Fight(boss);
            pattern.Finish(true);
            AdvanceTasks();
            CollectionAssert.AreEqual(new[] { 1f, 1f }, pattern.Speeds, "쉬고 나서 패턴을 되풀이한다");

            boss.Health.TakeDamage(new DamageInfo(600f));
            boss.Tick(Frame);
            pattern.Finish(true);
            AdvanceTasks();
            Assert.AreEqual(1, enraged.Speeds.Count);
            Assert.Greater(enraged.Speeds[0], 1f, "분노하면 빨라진다");
        }

        [Test]
        public void Enrage_ReplacesTheCycle()
        {
            var boss = CreateScriptedBoss(out var usual);
            var enraged = AddEnragedPattern(boss);
            Fight(boss);
            for (var i = 0; i < 3; i++)
            {
                Assert.AreSame(usual, Controller(boss).CurrentPattern, "분노하기 전에는 나오지 않는다");
                usual.Finish(true);
                AdvanceTasks();
            }

            Enrage(boss);
            Assert.AreSame(usual, Controller(boss).CurrentPattern, "하던 공격은 마저 한다");
            usual.Finish(true);
            AdvanceTasks();
            Assert.AreSame(enraged, Controller(boss).CurrentPattern, "분노하면 바로 다음 차례에 나온다");
            enraged.Finish(true);
            AdvanceTasks();
            Assert.AreSame(enraged, Controller(boss).CurrentPattern, "2페이즈는 그 목록만 되풀이한다");
        }

        [Test]
        public void Stunned_StartsNoPattern()
        {
            var boss = CreateScriptedBoss(out var pattern);
            Set(Controller(boss), "stunTime", Never);
            Fight(boss);
            pattern.Finish(false);
            AdvanceTasks(10);
            Assert.IsTrue(Controller(boss).IsStunned);
            Assert.IsNull(Controller(boss).CurrentPattern);
            Assert.AreEqual(1, pattern.Speeds.Count, "기절한 동안에는 공격하지 않는다");
        }

        [Test]
        public void PlayerDown_EnragedBossStaysEnraged()
        {
            var boss = CreateScriptedBoss(out _);
            AddEnragedPattern(boss);
            Fight(boss);
            Enrage(boss);
            Player.health = 0f;
            boss.Tick(Frame);
            Assert.AreEqual(EnemyState.Celebrating, boss.State);
            Assert.IsTrue(Controller(boss).IsEnraged, "몸은 붉은데 체력바만 평소 색으로 돌아가면 안 된다");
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
            AddEnragedPattern(prefab);
            var boss = SpawnAndFight(spawner, prefab);
            Enrage(boss);

            spawner.DespawnAll();
            Assert.AreSame(boss, spawner.SpawnAt(prefab, Vector3.forward * 5f));
            Assert.IsFalse(Controller(boss).IsEnraged, "걸어오는 동안 체력바가 분노한 색으로 보인다");
        }

        [Test]
        public void PooledBoss_StartsItsCycleOver()
        {
            var spawner = CreateSpawner();
            var prefab = CreateScriptedBoss(out var first);
            var second = prefab.gameObject.AddComponent<ScriptedPattern>();
            Controller(prefab).patterns = new BossPattern[] { first, second };
            AddEnragedPattern(prefab);
            var boss = SpawnAndFight(spawner, prefab);
            var controller = Controller(boss);
            Enrage(boss);
            ((ScriptedPattern)controller.CurrentPattern).Finish(true);
            AdvanceTasks();
            Assert.AreSame(controller.enragedPatterns[0], controller.CurrentPattern);

            spawner.DespawnAll();
            Assert.AreSame(boss, SpawnAndFight(spawner, prefab));
            foreach (var pattern in new[] { controller.patterns[0], controller.patterns[1], controller.patterns[0] })
            {
                Assert.AreSame(pattern, controller.CurrentPattern, "처음부터 다시, 분노 패턴 없이 돈다");
                ((ScriptedPattern)pattern).Finish(true);
                AdvanceTasks();
            }
        }

        [Test]
        public void Incite_BrokenWeakPoint_StunsAndClearsShields()
        {
            var boss = CreateInciteBoss(Never);
            var minion = CreateEnemy(data =>
            {
                data.MaxHealth = 40f;
                data.MaxShield = 80f;
            });
            Spawn(minion, 8f);
            Fight(boss);
            Controller(boss).NoteSummon(minion);
            AdvanceTasks();
            Assert.AreEqual("진격!", Controller(boss).Warning);
            Assert.Greater(Controller(boss).CastRatio, 0f);
            Assert.IsTrue(minion.IsHeld, "명령하는 동안 방패줄은 멈춰 선다");

            Break(boss.WeakPoints[0]);
            AdvanceTasks();
            Assert.IsTrue(Controller(boss).IsStunned);
            Assert.IsFalse(minion.IsHeld, "명령이 끊기면 다시 움직인다");
            Assert.AreEqual(0f, minion.Health.ShieldCurrent, "명령을 끊으면 방패줄의 쉴드가 깨진다");
            Assert.AreEqual(40f, minion.Health.Current, "몸 체력은 그대로다");
            Assert.IsEmpty(Player.Hits, "명령을 끊으면 방패줄이 밀지 않는다");
        }

        [Test]
        public void Incite_Finished_LeavesShieldsAndSlams()
        {
            var boss = CreateInciteBoss(0f);
            var minion = CreateEnemy(data =>
            {
                data.MaxShield = 80f;
                data.Damage = 10f;
            });
            Spawn(minion, 8f);
            Fight(boss);
            Controller(boss).NoteSummon(minion);
            AdvanceTasks(10);

            Assert.IsFalse(Controller(boss).IsStunned);
            Assert.AreEqual(80f, minion.Health.ShieldCurrent, "명령을 끝내면 쉴드가 남는다");
            Assert.IsFalse(minion.IsHeld, "민 뒤에는 다시 움직인다");
            Assert.AreEqual(1, Player.Hits.Count, "명령을 막지 못하면 방패줄이 민다");
            Assert.AreEqual(6f, Player.Hits[0].Amount, 0.01f);
        }

        [Test]
        public void ChargedBarrage_AllSpeakersBroken_StunsAndNeverFires()
        {
            var boss = CreateBarrageBoss(out var barrage, waves: 1, shotsPerWave: 1);
            barrage.weakPoints = new[] { AddWeakPoint(boss, false, 10f), AddWeakPoint(boss, false, 10f) };
            Set(barrage, "chargeTime", Never);
            Set(Controller(boss), "stunTime", Never);
            Fight(boss);
            foreach (var weakPoint in boss.WeakPoints) Assert.IsTrue(weakPoint.IsAlive, "모으는 동안 약점이 열린다");
            Assert.Greater(Controller(boss).CastRatio, 0f, "남은 시간을 화면에 보여줄 수 있어야 한다");

            Break(boss.WeakPoints[0]);
            AdvanceTasks(5);
            Assert.IsFalse(Controller(boss).IsStunned, "하나라도 남으면 계속 모은다");
            Break(boss.WeakPoints[1]);
            AdvanceTasks();
            Assert.IsTrue(Controller(boss).IsStunned);
            Assert.IsEmpty(Events.Fired, "저지하면 고함이 나가지 않는다");
            CollectionAssert.AreEqual(new[] { BossMoment.ChargeStarted, BossMoment.ChargeStopped }, Events.Moments);
        }

        [Test]
        public void ChargedBarrage_NotStopped_FiresAndClosesSpeakers()
        {
            var boss = CreateBarrageBoss(out var barrage, waves: 1, shotsPerWave: 1);
            barrage.weakPoints = new[] { AddWeakPoint(boss, false, 10f) };
            Set(barrage, "chargeTime", 0f);
            Fight(boss);
            AdvanceTasks(10);
            Assert.AreEqual(1, Events.Fired.Count, "막지 못하면 고함이 나간다");
            Assert.IsFalse(Controller(boss).IsStunned);
            Assert.IsFalse(boss.WeakPoints[0].IsAlive, "끝나면 약점을 닫는다");
        }

        [Test]
        public void Rally_BuffsNearbyEnemiesWhileSpeaking()
        {
            var boss = CreateRallyBoss(Never, Never);
            var minion = CreateMelee(data => data.MoveSpeed = 4f);
            Spawn(minion, 8f);
            Fight(boss);
            AdvanceTasks();

            CollectionAssert.Contains(boss.GetComponent<RallyPattern>().lines, Controller(boss).Warning);
            Assert.IsTrue(boss.WeakPoints[0].IsAlive, "연설하는 동안 확성기가 열린다");
            Assert.IsTrue(minion.IsRallied, "연설을 들은 적은 강화된다");
            Assert.AreEqual(1.5f, minion.RallyDamageScale, 0.01f);
            Assert.AreEqual(4f * 1.3f, minion.GetComponent<EnemyMover>().MoveSpeed, 0.01f);
            Assert.IsFalse(boss.IsRallied, "보스 자신은 강화되지 않는다");
        }

        [Test]
        public void Rally_BrokenMegaphone_ClearsBuffAndStuns()
        {
            var boss = CreateRallyBoss(Never, Never);
            var minion = CreateMelee();
            Spawn(minion, 8f);
            Fight(boss);
            AdvanceTasks();
            Assert.IsTrue(minion.IsRallied);

            Break(boss.WeakPoints[0]);
            AdvanceTasks();
            Assert.IsTrue(Controller(boss).IsStunned);
            Assert.IsFalse(minion.IsRallied, "확성기를 부수면 강화가 풀린다");
            Assert.AreEqual(1f, minion.RallyDamageScale, 0.01f);
        }

        [Test]
        public void Rally_Finished_KeepsBuffThenClears()
        {
            var boss = CreateRallyBoss(0f, Never);
            var minion = CreateMelee();
            Spawn(minion, 8f);
            Fight(boss);
            AdvanceTasks(10);

            Assert.IsFalse(Controller(boss).IsStunned);
            Assert.IsTrue(minion.IsRallied, "연설을 막지 못하면 강화가 잠시 남는다");

            Set(boss.GetComponent<RallyPattern>(), "lingerTime", 0f);
            var cleared = CreateRallyBoss(0f, 0f);
            var other = CreateMelee();
            Spawn(other, 8f);
            Fight(cleared);
            AdvanceTasks(10);
            Assert.IsFalse(other.IsRallied, "남은 시간이 끝나면 강화가 풀린다");
            Assert.IsFalse(Controller(cleared).IsStunned);
        }

        [Test]
        public void Summon_NotesMinionsSoTheOrderCanReachThem()
        {
            var boss = CreateBoss();
            var summon = boss.gameObject.AddComponent<SummonPattern>();
            summon.minionPrefab = CreateEnemy(data => data.MaxShield = 30f);
            Set(summon, "count", 1);
            Controller(boss).patterns = new BossPattern[] { summon };
            Set(Controller(boss), "restTime", Never);
            Enemy noted = null;
            EnableLifecycle(boss);
            boss.Spawn(CreateContext(summon: (_, _) =>
            {
                noted = CreateEnemy(data => data.MaxShield = 30f);
                Spawn(noted, 6f);
                return noted;
            }));
            Fight(boss);
            AdvanceTasks(10);

            Assert.AreEqual(30f, noted.Health.ShieldCurrent);
            Controller(boss).BreakSummonShields();
            Assert.AreEqual(0f, noted.Health.ShieldCurrent);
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
            Set(Controller(boss), "restTime", Never);
            boss.transform.SetPositionAndRotation(Vector3.forward * 5f, Quaternion.LookRotation(Vector3.back));
            EnableLifecycle(boss);
            boss.Spawn(CreateContext(summon: (prefab, position) =>
            {
                Assert.AreSame(summon.minionPrefab, prefab);
                called.Add(position);
                return null;
            }));
            Fight(boss);
            AdvanceTasks(10);

            Assert.AreEqual(3, called.Count, "한 번 외칠 때 정한 수만큼 나온다");
            Assert.AreEqual(2.5f, Vector3.Distance(called[0], called[1]), 0.01f);
            Assert.AreEqual(2.5f, Vector3.Distance(called[1], called[2]), 0.01f);
        }

        [Test]
        public void Summon_LeavesTheMiddleOpenWhenAsked()
        {
            var called = new List<Vector3>();
            var boss = CreateBoss();
            var summon = boss.gameObject.AddComponent<SummonPattern>();
            summon.minionPrefab = CreateMelee();
            Set(summon, "count", 3);
            Set(summon, "spacing", 2.4f);
            Set(summon, "centerGap", 3.6f);
            Set(summon, "forward", 2f);
            Controller(boss).patterns = new BossPattern[] { summon };
            Set(Controller(boss), "restTime", Never);
            boss.transform.SetPositionAndRotation(Vector3.forward * 5f, Quaternion.LookRotation(Vector3.back));
            EnableLifecycle(boss);
            boss.Spawn(CreateContext(summon: (_, position) =>
            {
                called.Add(position);
                return null;
            }));
            Fight(boss);
            AdvanceTasks(10);

            Assert.AreEqual(3, called.Count);
            foreach (var position in called)
                Assert.Greater(Mathf.Abs(position.x - boss.transform.position.x), 3f, "보스 앞 가운데는 비워 둔다");
        }

        [Test]
        public void Barrage_EveryShotHitsUnlessShotDown()
        {
            var boss = CreateBarrageBoss(out _, waves: 2, shotsPerWave: 4);
            Fight(boss);
            AdvanceTasks(10);
            Assert.AreEqual(8, Events.Fired.Count);

            Events.Fired[0].TakeDamage(new DamageInfo(1f));
            Advance(5f);
            Assert.AreEqual(7, Player.Hits.Count, "격추한 한 발만 빠지고 모두 맞는다");
            Assert.AreEqual(6f, Player.Hits[0].Amount, 0.01f);
        }

        [Test]
        public void Barrage_NeighbouringWavesSpreadDifferently()
        {
            const int shots = 5;
            var boss = CreateBarrageBoss(out _, waves: 5, shotsPerWave: shots);
            Fight(boss);
            AdvanceTasks(10);
            Assert.AreEqual(5 * shots, Events.Fired.Count);
            Advance(0.3f);

            for (var i = shots; i < Events.Fired.Count; i += shots)
            {
                var moved = 0f;
                for (var shot = 0; shot < shots; shot++)
                    moved += Vector3.Distance(Events.Fired[i + shot].transform.position,
                        Events.Fired[i + shot - shots].transform.position);
                Assert.Greater(moved, 1f, "이어지는 두 물결이 같은 자리로 날아오면 같은 곳만 쏘면 된다");
            }
        }

        [Test]
        public void Barrage_HeavyShotComesOnceAndHurtsMore()
        {
            var boss = CreateBarrageBoss(out var barrage, waves: 2, shotsPerWave: 3);
            barrage.heavyPrefab = CreateProjectile();
            Set(barrage.heavyPrefab, "maxHealth", 100f);
            Set(barrage, "heavyDamageScale", 3f);
            Fight(boss);
            AdvanceTasks(10);
            Assert.AreEqual(2 * 3 + 1, Events.Fired.Count, "큰 투사체는 한 번만 함께 나온다");

            foreach (var projectile in Events.Fired) projectile.TakeDamage(new DamageInfo(60f));
            Advance(5f);
            Assert.AreEqual(1, Player.Hits.Count, "작은 것은 한 발에 사라지고 큰 것만 남는다");
            Assert.AreEqual(12f * 3f, Player.Hits[0].Amount, 0.01f);
        }

        [Test]
        public void Death_StopsBarrageAndClearsItsShots()
        {
            var boss = CreateBarrageBoss(out var barrage, waves: 3, shotsPerWave: 4);
            Set(barrage, "waveInterval", Never);
            Fight(boss);
            AdvanceTasks(10);
            Assert.AreEqual(4, Events.Fired.Count, "첫 물결만 나간 순간이어야 한다");

            boss.Health.TakeDamage(new DamageInfo(99999f));
            AdvanceTasks(10);
            Advance(5f);
            Assert.AreEqual(4, Events.Fired.Count);
            Assert.AreEqual(4, Events.ShotDown.Count, "쏜 투사체는 보스와 함께 터진다");
            Assert.IsEmpty(Player.Hits, "보스를 쓰러뜨린 뒤에는 맞지 않는다");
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

        private Enemy CreateRallyBoss(float rallyTime, float lingerTime)
        {
            var enemy = CreateBoss();
            var rally = enemy.gameObject.AddComponent<RallyPattern>();
            rally.lines = new[] { "퍼리는 절대 안 돼!", "전부 아웃이다!" };
            rally.weakPoints = new[] { AddWeakPoint(enemy, false, 10f) };
            Set(rally, "rallyTime", rallyTime);
            Set(rally, "lingerTime", lingerTime);
            Set(rally, "damageScale", 1.5f);
            Set(rally, "speedScale", 1.3f);
            var controller = Controller(enemy);
            controller.patterns = new BossPattern[] { rally };
            Set(controller, "restTime", Never);
            Set(controller, "stunTime", Never);
            return enemy;
        }

        private Enemy CreateInciteBoss(float orderTime)
        {
            var enemy = CreateBoss();
            var incite = enemy.gameObject.AddComponent<IncitePattern>();
            incite.warning = "진격!";
            Set(incite, "slamDamageScale", 0.6f);
            incite.weakPoints = new[] { AddWeakPoint(enemy, false, 10f) };
            Set(incite, "orderTime", orderTime);
            var controller = Controller(enemy);
            controller.patterns = new BossPattern[] { incite };
            Set(controller, "restTime", Never);
            Set(controller, "stunTime", Never);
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

        private Enemy CreateBarrageBoss(out BarragePattern barrage, int waves, int shotsPerWave)
        {
            var enemy = CreateBoss();
            barrage = enemy.gameObject.AddComponent<BarragePattern>();
            barrage.projectilePrefab = CreateProjectile();
            barrage.muzzle = CreateChild(enemy.transform, "Muzzle");
            Set(barrage, "waves", waves);
            Set(barrage, "shotsPerWave", shotsPerWave);
            Set(barrage, "waveInterval", 0f);
            Set(barrage, "damageScale", 0.5f);
            Controller(enemy).patterns = new BossPattern[] { barrage };
            Set(Controller(enemy), "restTime", Never);
            return enemy;
        }

        private static ScriptedPattern AddEnragedPattern(Enemy boss)
        {
            var pattern = boss.gameObject.AddComponent<ScriptedPattern>();
            Controller(boss).enragedPatterns = new BossPattern[] { pattern };
            return pattern;
        }

        private static void Enrage(Enemy boss)
        {
            boss.Health.TakeDamage(new DamageInfo(boss.Health.Max * 0.6f));
            boss.Tick(Frame);
            Assert.IsTrue(Controller(boss).IsEnraged);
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
