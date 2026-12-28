using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>적이 많이 몰려도 길이 막혀 멈추거나 튕겨 나가지 않는지 확인한다.</summary>
    public sealed class CrowdTests : EnemyTestBase
    {
        [Test]
        public void Walker_PassesGapNarrowerThanItsBody()
        {
            // 폭 0.8m인 둘이 1.4m 떨어져 서면 사이는 0.6m뿐이다.
            var left = StandAt(-0.7f, 7f);
            var right = StandAt(0.7f, 7f);
            var walker = CreateMelee();
            SpawnAt(walker, new Vector3(0f, 0f, 15f), LineTo(0f));

            var time = AdvanceUntil(() => walker.State == EnemyState.Attacking, "좁은 틈을 지나 공격 자리에 도착",
                left, right, walker);
            Assert.Less(time, 8f, "틈 앞에서 오래 멈춰 있었다");
        }

        [Test]
        public void KnockedBackWalker_StillGoesAroundOthers()
        {
            var standing = StandAt(0f, 7f);
            var walker = CreateMelee();
            SpawnAt(walker, new Vector3(0f, 0f, 9f), LineTo(0f));
            Advance(0.5f, standing, walker);
            walker.Health.TakeDamage(new DamageInfo(1f, null, Vector3.forward, 15f));

            var closest = float.MaxValue;
            AdvanceUntil(() =>
            {
                closest = Mathf.Min(closest, Distance(walker, standing));
                return walker.State == EnemyState.Attacking;
            }, "밀려났다가 돌아와 공격 자리에 도착", standing, walker);
            Assert.GreaterOrEqual(closest, (standing.BodyWidth + walker.BodyWidth) * 0.5f - 0.01f,
                "총에 밀려난 적이 앞의 적을 뚫고 지나갔다");
        }

        [Test]
        public void OverlappingEnemies_SeparateWithoutJumping()
        {
            var standing = StandAt(0f, 7f);
            var walker = CreateMelee(data => data.MoveSpeed = 4f);
            SpawnAt(walker, new Vector3(0.1f, 0f, 7.1f), LineTo(0f));
            AdvanceUntil(() => walker.State == EnemyState.Approaching, "등장이 끝남", standing, walker);

            for (var time = 0f; time < 1f; time += Frame)
            {
                var before = walker.transform.position;
                Tick(Frame, standing, walker);
                Assert.LessOrEqual(Vector3.Distance(before, walker.transform.position), 4f * Frame * 3f + 0.001f,
                    "한 프레임에 튕겨 나갔다");
            }
            Assert.GreaterOrEqual(Distance(walker, standing), (standing.BodyWidth + walker.BodyWidth) * 0.5f - 0.01f);
        }

        [Test]
        public void StrafingFlyer_LeavesGroundSlotsOpen()
        {
            var room = new Footprint(0.45f, true).Widen(1.6f);
            Assert.IsFalse(room.Blocks(new Footprint(0.5f)), "좌우로 오가는 폭이 넓을 뿐 몸이 큰 것은 아니다");
            Assert.IsTrue(room.Blocks(new Footprint(0.45f, true)), "나는 적끼리는 그 폭만큼 떨어진다");
        }

        [Test]
        public void CrowdedBattle_NobodyMarchesInPlace([NUnit.Framework.Range(1, 6)] int seed)
        {
            const float Patience = 2f;
            Random.InitState(seed);
            var slots = new AttackSlots(Vector3.zero, Vector3.forward, 100f, 1.6f, 5);
            var alive = new List<Enemy>();
            var deaths = new Dictionary<Enemy, float>();
            var last = new Dictionary<Enemy, (Vector3 Position, float Time)>();
            for (var time = 0f; time < 60f; time += Frame)
            {
                if (alive.Count < 25 && Mathf.FloorToInt(time / 0.8f) > Mathf.FloorToInt((time - Frame) / 0.8f))
                {
                    var enemy = CreateRandomEnemy();
                    SpawnAt(enemy, new Vector3(Random.Range(-14f, 14f), 0f, 34f), slots);
                    alive.Add(enemy);
                    deaths[enemy] = time + Random.Range(12f, 40f);
                    last[enemy] = (enemy.transform.position, time);
                }
                Tick(Frame, alive.ToArray());
                for (var i = alive.Count - 1; i >= 0; i--)
                {
                    var enemy = alive[i];
                    var walking = enemy.State == EnemyState.Approaching && enemy.GetComponent<EnemyMover>().IsMoving;
                    if (!walking || Vector3.Distance(last[enemy].Position, enemy.transform.position) > 0.3f)
                        last[enemy] = (enemy.transform.position, time);
                    Assert.Less(time - last[enemy].Time, Patience,
                        $"{time:0}초에 {enemy.transform.position}에서 걷기만 하고 나아가지 못한다");
                    if (time < deaths[enemy]) continue;
                    enemy.Health.TakeDamage(new DamageInfo(99999f));
                    alive.RemoveAt(i);
                }
            }
        }

        [Test]
        public void RetreatingEnemy_IsWalking()
        {
            var enemy = CreateMelee();
            Spawn(enemy, 3f);
            AdvanceUntil(() => enemy.State == EnemyState.Attacking, "공격 자리에 도착", enemy);
            Advance(0.2f, enemy);
            var mover = enemy.GetComponent<EnemyMover>();
            Assert.IsFalse(mover.IsMoving);

            enemy.Retreat();
            Tick(Frame, enemy);
            Assert.IsTrue(mover.IsMoving, "달아나는 동안 발소리와 먼지가 나야 한다");
        }

        // 실제 적들의 몸집, 속도, 사거리와 비슷하게 만든다.
        private Enemy CreateRandomEnemy()
        {
            var kind = Random.Range(0, 4);
            var enemy = CreateMelee(data =>
            {
                data.MaxHealth = 9999f;
                data.AttackRange = new[] { 3f, 4f, 12f, 14f }[kind];
                data.MoveSpeed = new[] { 5f, 2f, 4f, 5f }[kind];
                if (kind != 3) return;
                data.HoverHeight = 4f;
                data.StrafeWidth = 1.6f;
                data.StrafeSpeed = 2.4f;
            });
            if (kind == 1) enemy.GetComponentInChildren<BoxCollider>().size = new Vector3(1.15f, 2.4f, 0.6f);
            return enemy;
        }

        private Enemy StandAt(float x, float distance)
        {
            var enemy = CreateMelee(data => data.AttackRange = distance);
            SpawnAt(enemy, new Vector3(x, 0f, distance), LineTo(x));
            AdvanceUntil(() => enemy.State == EnemyState.Attacking, "자리에 섬", enemy);
            return enemy;
        }

        /// <summary>x에서 플레이어 쪽을 보는 한 줄짜리 자리.</summary>
        private static AttackSlots LineTo(float x) => new AttackSlots(Vector3.right * x, Vector3.forward, 10f, 5f);

        private void SpawnAt(Enemy enemy, Vector3 position, AttackSlots slots)
        {
            enemy.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.back));
            EnableLifecycle(enemy);
            enemy.Spawn(new EnemyContext(Player.transform, Player, slots, Crowd, Launcher, null));
        }

        private static float Distance(Component a, Component b) =>
            Vector3.Distance(a.transform.position, b.transform.position);
    }
}
