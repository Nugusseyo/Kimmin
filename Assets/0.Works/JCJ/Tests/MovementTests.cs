using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>공격 자리 배정, 서로 비켜 가기, 프레임이 끊겨도 튀지 않는 이동.</summary>
    public sealed class MovementTests : EnemyTestBase
    {
        // 엔진이 한 프레임에 흘리는 가장 긴 시간(Maximum Allowed Timestep).
        private const float LongestFrame = 1f / 3f;

        [TestCase(4f, 5)]
        [TestCase(12f, 10)]
        public void AttackSlots_MinimumOnlyWidensShortRows(float range, int expected)
        {
            var limited = new AttackSlots(Vector3.zero, Vector3.forward, 80f, 1.6f, 5);
            var attacking = 0;
            for (var i = 0; i < 12; i++)
                if (limited.Reserve(new object(), range, default, Vector3.zero, out _)) attacking++;
            Assert.AreEqual(expected, attacking);
        }

        [Test]
        public void AttackSlots_AreUniqueAndReusable()
        {
            var points = new HashSet<Vector3>();
            var owners = new List<object>();
            var waiting = 0;
            for (var i = 0; i < 8; i++)
            {
                var owner = new object();
                owners.Add(owner);
                if (!Slots.Reserve(owner, 4f, default, Vector3.forward * 20f, out var point)) waiting++;
                Assert.IsTrue(points.Add(point), "두 적에게 같은 자리를 주면 안 된다");
            }
            Assert.Greater(waiting, 0);

            Slots.Release(owners[0]);
            Assert.IsTrue(Slots.Reserve(owners[7], 4f, default, Vector3.forward * 20f, out _), "빈 자리는 다시 쓴다");
            foreach (var owner in owners) Slots.Release(owner);
            Assert.AreEqual(0, Slots.ReservedCount);
        }

        [Test]
        public void AttackSlots_LeaveRoomForWideBodies()
        {
            var taken = new List<(Vector3 Point, float Radius)>();
            for (var i = 0; i < 8; i++)
            {
                var radius = i % 2 == 0 ? 0.4f : 1.1f;
                Slots.Reserve(new object(), 4f, new Footprint(radius), Vector3.forward * 20f, out var point);
                foreach (var other in taken)
                    Assert.Greater(Vector3.Distance(point, other.Point), radius + other.Radius, "자리에 선 몸이 겹친다");
                taken.Add((point, radius));
            }
        }

        [TestCase(0.5f, false, 0.5f, false, true, TestName = "Footprint_GroundBlocksGround")]
        [TestCase(0.5f, true, 0.5f, true, true, TestName = "Footprint_FlyerBlocksFlyer")]
        [TestCase(0.5f, false, 0.5f, true, false, TestName = "Footprint_FlyerPassesOverGround")]
        [TestCase(2f, false, 0.5f, true, true, TestName = "Footprint_FlyerGoesAroundGiant")]
        public void Footprint_DecidesWhoBlocksWhom(float a, bool aFlies, float b, bool bFlies, bool expected)
        {
            var first = new Footprint(a, aFlies);
            var second = new Footprint(b, bFlies);
            Assert.AreEqual(expected, first.Blocks(second));
            Assert.AreEqual(expected, second.Blocks(first), "서로 같은 판단을 해야 한다");
        }

        [Test]
        public void WaitingEnemy_TakesFrontSlotWhenItOpens()
        {
            // 3m 줄에는 자리가 둘뿐이라 셋째는 뒷줄에서 기다린다.
            var enemies = new[] { CreateMelee(), CreateMelee(), CreateMelee() };
            foreach (var enemy in enemies) Spawn(enemy, 10f);
            Advance(8f, enemies);
            Assert.AreEqual(EnemyState.Attacking, enemies[0].State);
            Assert.AreEqual(EnemyState.Attacking, enemies[1].State);
            Assert.AreEqual(EnemyState.Approaching, enemies[2].State, "자리가 없으면 공격하지 않고 기다린다");
            Assert.AreEqual(6f, DistanceToPlayer(enemies[2]), 0.3f, "뒷줄에 서서 기다린다");

            enemies[0].Health.TakeDamage(new DamageInfo(999f));
            Advance(4f, enemies);
            Assert.AreEqual(EnemyState.Attacking, enemies[2].State, "앞자리가 나면 나와서 공격한다");
            Assert.AreEqual(3f, DistanceToPlayer(enemies[2]), 0.25f);
        }

        [TestCase(true, TestName = "Crowd_WalkerGoesAroundStandingEnemy")]
        [TestCase(false, TestName = "Crowd_WithoutItBodiesOverlap")]
        public void Crowd_KeepsBodiesApart(bool sameCrowd)
        {
            // 플레이어 정면의 한 줄에 세워, 비켜 가지 않으면 반드시 부딪히게 한다.
            var line = new AttackSlots(Vector3.zero, Vector3.forward, 10f, 5f);
            var standing = CreateMelee(data => data.AttackRange = 7f);
            SpawnInLine(standing, 7f, line, Crowd);
            AdvanceUntil(() => standing.State == EnemyState.Attacking, "길을 막고 섬", standing);

            var walker = CreateMelee();
            SpawnInLine(walker, 15f, line, sameCrowd ? Crowd : new EnemyCrowd());
            var closest = float.MaxValue;
            AdvanceUntil(() =>
            {
                closest = Mathf.Min(closest,
                    Vector3.Distance(walker.transform.position, standing.transform.position));
                return walker.State == EnemyState.Attacking;
            }, "막은 적을 지나 공격 자리에 도착", standing, walker);

            var bodies = (standing.BodyWidth + walker.BodyWidth) * 0.5f;
            if (sameCrowd) Assert.GreaterOrEqual(closest, bodies - 0.01f, "지나가는 동안 몸이 겹치지 않는다");
            else Assert.Less(closest, bodies * 0.5f, "막힌 길이 아니면 위의 경우를 시험한 것이 아니다");
        }

        [Test]
        public void Crowd_ElitesKeepTheirWiderBodiesApart()
        {
            var elite = EnemyPower.Normal.AsElite(EliteStats);
            var line = new AttackSlots(Vector3.zero, Vector3.forward, 10f, 5f);
            var standing = CreateMelee(data => data.AttackRange = 7f);
            SpawnInLine(standing, 7f, line, Crowd, elite);
            AdvanceUntil(() => standing.State == EnemyState.Attacking, "길을 막고 섬", standing);

            var walker = CreateMelee();
            SpawnInLine(walker, 15f, line, Crowd, elite);
            var closest = float.MaxValue;
            AdvanceUntil(() =>
            {
                closest = Mathf.Min(closest,
                    Vector3.Distance(walker.transform.position, standing.transform.position));
                return walker.State == EnemyState.Attacking;
            }, "막은 적을 지나 공격 자리에 도착", standing, walker);
            Assert.GreaterOrEqual(closest, 0.8f * 1.5f - 0.01f, "커진 몸끼리도 겹치지 않는다");
        }

        [Test]
        public void SlowedEnemy_WalksSlower_UntilItEnds()
        {
            var enemy = CreateMelee(data =>
            {
                data.MoveSpeed = 5f;
                data.SpeedVariation = 0f;
                data.SpawnDuration = 0f;
            });
            Spawn(enemy, 30f);
            enemy.Tick(0f);
            var start = enemy.transform.position;
            enemy.Slow(0.4f, 1f);
            Advance(1f, enemy);
            var slowed = Vector3.Distance(start, enemy.transform.position);
            Assert.AreEqual(3f, slowed, 0.15f);
            start = enemy.transform.position;
            Advance(1f, enemy);
            Assert.AreEqual(5f, Vector3.Distance(start, enemy.transform.position), 0.15f, "시간이 지나면 원래 속도로 걷는다");
        }

        [Test]
        public void SameKind_WalksAtSlightlyDifferentSpeeds()
        {
            var slowest = float.MaxValue;
            var fastest = 0f;
            for (var i = 0; i < 20; i++)
            {
                var enemy = CreateMelee(data =>
                {
                    data.MoveSpeed = 5f;
                    data.SpeedVariation = 0.1f;
                    data.SpawnDuration = 0f;
                });
                Spawn(enemy, 30f);
                enemy.Tick(0f);
                Advance(2f, enemy);
                var speed = Vector3.Distance(Vector3.forward * 30f, enemy.transform.position) / 2f;
                slowest = Mathf.Min(slowest, speed);
                fastest = Mathf.Max(fastest, speed);
                enemy.gameObject.SetActive(false);
            }
            Assert.GreaterOrEqual(slowest, 4.5f - 0.001f);
            Assert.LessOrEqual(fastest, 5.5f + 0.001f, "정한 비율보다 빨라지지 않는다");
            Assert.Greater(fastest - slowest, 0.5f, "눈에 띄게 흩어져야 한다");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Feet_MatchGroundSpeed(bool isElite)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/0.Works/JCJ/Prefabs/Enemy_Rusher.prefab");
            var enemy = Track(Object.Instantiate(prefab)).GetComponent<Enemy>();
            Spawn(enemy, 30f);
            enemy.Spawn(CreateContext(), isElite ? EnemyPower.Normal.AsElite(EliteStats) : EnemyPower.Normal);
            AdvanceUntil(() => enemy.State == EnemyState.Approaching, "등장이 끝남", enemy);
            var from = DistanceToPlayer(enemy);
            Advance(1f, enemy);

            // 재생 속도 1일 때 발이 나아가는 거리에, 커진 몸의 보폭을 곱하면 실제로 간 거리여야 한다.
            var playback = enemy.GetComponentInChildren<Animator>().GetFloat("MoveSpeed");
            var stride = enemy.GetComponent<EnemyView>().strideSpeed * enemy.transform.localScale.x;
            Assert.AreEqual(from - DistanceToPlayer(enemy), playback * stride, 0.01f, "발이 땅에서 미끄러진다");
        }

        [Test]
        public void Crowd_FlyerPassesStraightOverGroundEnemy()
        {
            var line = new AttackSlots(Vector3.zero, Vector3.forward, 10f, 5f);
            var standing = CreateMelee(data => data.AttackRange = 7f);
            SpawnInLine(standing, 7f, line, Crowd);
            var flyer = CreateMelee(data => data.HoverHeight = 4f);
            SpawnInLine(flyer, 15f, line, Crowd);

            var widest = 0f;
            AdvanceUntil(() =>
            {
                widest = Mathf.Max(widest, Mathf.Abs(flyer.transform.position.x));
                return flyer.State == EnemyState.Attacking;
            }, "공격 자리에 도착", standing, flyer);
            Assert.AreEqual(0f, widest, 0.01f, "땅의 적을 피해 돌아가지 않는다");
            Assert.AreEqual(4f, flyer.transform.position.y, 0.01f, "정해진 높이로 난다");
        }

        [Test]
        public void Walk_LongFrame_NeverOutrunsMoveSpeedOrSlot([Values(1f / 60f, 0.1f, LongestFrame)] float deltaTime)
        {
            var enemy = CreateMelee(data =>
            {
                data.MoveSpeed = 6f;
                data.SpawnDuration = 0f;
            });
            Spawn(enemy, 30f);
            for (var time = 0f; time < 8f; time += deltaTime)
            {
                var before = enemy.transform.position;
                enemy.Tick(deltaTime);
                Assert.LessOrEqual(Vector3.Distance(before, enemy.transform.position), 6f * deltaTime + 0.001f,
                    "한 프레임에 이동 속도보다 멀리 갔다");
            }
            Assert.AreEqual(EnemyState.Attacking, enemy.State);
            Assert.AreEqual(3f, DistanceToPlayer(enemy), 0.21f, "공격 자리를 지나치지 않는다");
        }

        [Test]
        public void Strafe_LongFrame_StaysAroundSlot([Values(1f / 60f, LongestFrame)] float deltaTime)
        {
            var enemy = CreateMelee(data =>
            {
                data.AttackRange = 10f;
                data.MoveSpeed = 5f;
                data.HoverHeight = 4f;
                data.StrafeWidth = 1.6f;
                data.StrafeSpeed = 2.4f;
                data.SpawnDuration = 0f;
            });
            Spawn(enemy, 10f);
            AdvanceUntil(() => enemy.State == EnemyState.Attacking, "공격 자리에 도착", enemy);

            var left = float.MaxValue;
            var right = float.MinValue;
            for (var time = 0f; time < 12f; time += deltaTime)
            {
                var before = enemy.transform.position;
                enemy.Tick(deltaTime);
                var after = enemy.transform.position;
                Assert.LessOrEqual(Vector3.Distance(before, after), 5f * deltaTime + 0.001f, "순간이동했다");
                left = Mathf.Min(left, after.x);
                right = Mathf.Max(right, after.x);
            }
            Assert.That(right - left, Is.InRange(2f, 3.3f), "좌우로 오가되 한쪽 1.6m를 벗어나지 않는다");
        }

        [TestCase(1f / 30f)]
        [TestCase(0.1f)]
        [TestCase(LongestFrame)]
        public void Knockback_LongFrame_PushesAboutAsFar(float deltaTime)
        {
            var normal = PushedDistance(1f / 60f);
            Assert.AreEqual(1f, PushedDistance(deltaTime) / normal, 0.5f,
                $"60프레임에서는 {normal:0.0}m 밀리는데, 한 프레임이 {deltaTime:0.00}초면 {PushedDistance(deltaTime):0.0}m 밀린다");
        }

        [Test]
        public void HitWhileSpawning_DoesNotStoreUpKnockback()
        {
            var enemy = CreateEnemy(data =>
            {
                data.MoveSpeed = 0f;
                data.SpawnDuration = 1f;
            });
            Spawn(enemy, 10f);
            for (var i = 0; i < 5; i++)
                enemy.Health.TakeDamage(new DamageInfo(1f, null, Vector3.forward, 5f));
            Advance(2f, enemy);
            Assert.AreEqual(EnemyState.Approaching, enemy.State);
            Assert.AreEqual(10f, DistanceToPlayer(enemy), 0.001f, "등장이 끝나는 순간 튀어 나가면 안 된다");
        }

        [Test]
        public void HitDirection_LengthDoesNotChangeForce()
        {
            var info = new DamageInfo(1f, null, new Vector3(0f, 0f, 20f), 5f);
            Assert.AreEqual(Vector3.forward, info.Direction, "무기가 거리 벡터를 그대로 넘겨도 멀리 날아가면 안 된다");
        }

        [Test]
        public void KnockbackResistance_ReducesPush()
        {
            Assert.AreEqual(0f, PushedDistance(Frame, 1f), 0.001f, "저항이 1이면 밀리지 않는다");
            Assert.AreEqual(PushedDistance(Frame) * 0.5f, PushedDistance(Frame, 0.5f), 0.001f);
        }

        /// <summary>제자리에 선 적을 초속 10m로 밀었을 때 멈출 때까지 밀려난 거리.</summary>
        private float PushedDistance(float deltaTime, float resistance = 0f)
        {
            var enemy = CreateEnemy(data =>
            {
                data.MoveSpeed = 0f;
                data.SpawnDuration = 0f;
                data.KnockbackResistance = resistance;
            });
            Spawn(enemy, 10f);
            enemy.Tick(deltaTime);
            enemy.Health.TakeDamage(new DamageInfo(1f, null, Vector3.forward, 10f));
            for (var time = 0f; time < 3f; time += deltaTime) enemy.Tick(deltaTime);
            var distance = DistanceToPlayer(enemy) - 10f;
            enemy.gameObject.SetActive(false);
            return distance;
        }

        private void SpawnInLine(Enemy enemy, float distance, AttackSlots line, EnemyCrowd crowd) =>
            SpawnInLine(enemy, distance, line, crowd, EnemyPower.Normal);

        private void SpawnInLine(Enemy enemy, float distance, AttackSlots line, EnemyCrowd crowd, EnemyPower power)
        {
            enemy.transform.SetPositionAndRotation(Vector3.forward * distance, Quaternion.LookRotation(Vector3.back));
            EnableLifecycle(enemy);
            enemy.Spawn(new EnemyContext(Player.transform, Player, line, crowd, Launcher, null), power);
        }
    }
}
