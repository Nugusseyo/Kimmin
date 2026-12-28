using NUnit.Framework;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>접근, 예고, 타격, 엄폐물, 플레이어가 쓰러진 뒤의 행동.</summary>
    public sealed class CombatTests : EnemyTestBase
    {
        [Test]
        public void Melee_WalksInThenRepeatsTelegraphHitAndRest()
        {
            var enemy = CreateMelee(data => data.SpawnDuration = 0.4f);
            Spawn(enemy, 10f);
            var spawning = AdvanceUntil(() => enemy.State == EnemyState.Approaching, "등장을 마치고 걷기 시작", enemy);
            Assert.AreEqual(0.4f, spawning, Frame * 1.5f);
            AdvanceUntil(() => enemy.State == EnemyState.Attacking, "공격 자리에 도착", enemy);
            Assert.AreEqual(3f, DistanceToPlayer(enemy), 0.25f, "공격 거리에서 멈춘다");
            Assert.IsEmpty(Player.Hits, "걸어오는 동안에는 때리지 않는다");

            var telegraph = AdvanceUntil(() => Player.Hits.Count == 1, "첫 타격", enemy);
            Assert.AreEqual(0.5f, telegraph, Frame * 1.5f, "예고 시간이 지나야 때린다");
            Assert.AreEqual(5f, Player.Hits[0].Amount);

            var rest = AdvanceUntil(() => Player.Hits.Count == 2, "두 번째 타격", enemy);
            Assert.AreEqual(1f + 0.5f, rest, Frame * 2.5f, "쉬고 다시 예고한 뒤에 때린다");
        }

        [Test]
        public void Melee_LongFrame_HitsOnlyOnce()
        {
            var enemy = CreateMelee();
            Spawn(enemy, 3f);
            AdvanceUntil(() => enemy.State == EnemyState.Attacking, "공격 자리에 도착", enemy);

            enemy.Tick(20f);
            Assert.AreEqual(1, Player.Hits.Count, "게임이 멈췄다 풀려도 밀린 공격이 한꺼번에 들어오지 않는다");
        }

        [Test]
        public void AttackMotion_StartsLeadTimeBeforeHit()
        {
            var enemy = CreateMelee();
            var view = enemy.gameObject.AddComponent<EnemyView>();
            view.visual = CreateChild(enemy.transform, "Visual");
            view.attackLead = 0.3f;
            enemy.gameObject.AddComponent<AttackAnnouncer>().kind = AttackKind.Slam;
            Spawn(enemy, 3f);

            AdvanceUntil(() => Events.Attacked.Count == 1, "공격 동작 시작", enemy);
            Assert.IsEmpty(Player.Hits, "동작이 먼저 나오고 나중에 맞는다");
            Assert.AreEqual(AttackKind.Slam, Events.Attacked[0].Kind);
            var lead = AdvanceUntil(() => Player.Hits.Count == 1, "타격", enemy);
            Assert.AreEqual(0.3f, lead, Frame * 1.5f, "동작의 맞는 순간과 피해 시점이 같다");
            Assert.AreEqual(1, Events.Attacked.Count, "한 번 때릴 때 동작도 한 번만 나온다");
        }

        [Test]
        public void KilledDuringTelegraph_DealsNoDamage()
        {
            // 같은 조건에서 살아남은 적은 때리므로, 피해가 없다면 죽었기 때문이다.
            var killed = CreateMelee(data => data.Damage = 100f);
            var survivor = CreateMelee(data => data.Damage = 1f);
            Spawn(killed, 3f);
            Spawn(survivor, 3f);
            AdvanceUntil(() => killed.State == EnemyState.Attacking && survivor.State == EnemyState.Attacking,
                "둘 다 공격 자리에 도착", killed, survivor);
            Advance(0.2f, killed, survivor);
            Assert.IsEmpty(Player.Hits, "아직 예고 중이어야 한다");

            killed.Health.TakeDamage(new DamageInfo(999f));
            Advance(2f, killed, survivor);
            Assert.IsTrue(Player.Hits.Exists(hit => hit.Amount == 1f), "살아남은 적은 때린다");
            Assert.IsFalse(Player.Hits.Exists(hit => hit.Amount == 100f), "예고 중에 죽은 적은 때리지 못한다");
        }

        [TestCase(15f, false)]
        [TestCase(1f, true)]
        public void Melee_HitsOnlyIfStillInReach(float knockback, bool expectHit)
        {
            // 때리기 전에 되돌아오지 못하도록 느린 적으로 시험한다.
            var enemy = CreateMelee(data => data.MoveSpeed = 0.5f);
            Spawn(enemy, 3f);
            AdvanceUntil(() => enemy.State == EnemyState.Attacking, "공격 자리에 도착", enemy);

            enemy.Health.TakeDamage(new DamageInfo(1f, null, Vector3.forward, knockback));
            Advance(0.7f, enemy);
            Assert.AreEqual(expectHit, Player.Hits.Count == 1,
                $"플레이어에게서 {DistanceToPlayer(enemy):0.0}m 떨어진 채로 때릴 시간이 지났다");
            AdvanceUntil(() => Player.Hits.Count > 0, "밀려났던 적도 돌아와 때림", enemy);
        }

        [Test]
        public void Cover_TakesMeleeHitsUntilBroken_ThenPlayerIsHit()
        {
            var cover = CreateHealth("Cover", 10f);
            var enemy = CreateMelee();
            Spawn(enemy, 3f, cover);

            AdvanceUntil(() => !cover.IsAlive, "엄폐물이 부서짐", enemy);
            Assert.AreEqual(2, cover.Hits.Count, "체력 10인 엄폐물은 5씩 두 번 맞고 부서진다");
            Assert.IsEmpty(Player.Hits, "엄폐물이 서 있는 동안 플레이어는 맞지 않는다");

            AdvanceUntil(() => Player.Hits.Count == 1, "엄폐물이 부서진 뒤 플레이어가 맞음", enemy);
            Assert.AreEqual(2, cover.Hits.Count, "부서진 엄폐물은 더 맞지 않는다");
        }

        [Test]
        public void CoverBreaker_HitsHarderOnlyWhileCoverStands()
        {
            var cover = CreateHealth("Cover", 20f);
            var enemy = CreateMelee();
            Set(enemy.GetComponent<MeleeAttack>(), "coverDamageScale", 2f);
            Spawn(enemy, 3f, cover);

            AdvanceUntil(() => Player.Hits.Count == 1, "엄폐물이 부서진 뒤 플레이어가 맞음", enemy);
            Assert.AreEqual(2, cover.Hits.Count, "체력 20인 엄폐물은 두 배인 10씩 두 번 맞고 부서진다");
            Assert.AreEqual(10f, cover.Hits[0].Amount);
            Assert.AreEqual(5f, Player.Hits[0].Amount, "플레이어는 보통 피해를 받는다");
        }

        [Test]
        public void Cover_DoesNotStopProjectiles()
        {
            var cover = CreateHealth("Cover", 1000f);
            var enemy = CreateShooter();
            Spawn(enemy, 8f, cover);

            AdvanceUntil(() => Player.Hits.Count == 2, "투사체 두 발이 플레이어에게 명중", enemy);
            Assert.AreEqual(8f, Player.Hits[0].Amount);
            Assert.IsEmpty(cover.Hits, "투사체는 엄폐물을 넘어온다");
        }

        [TestCase(EnemyState.Approaching)]
        [TestCase(EnemyState.Attacking)]
        public void PlayerDown_EnemyCelebratesAndStopsAttacking(EnemyState when)
        {
            var enemy = CreateMelee();
            Spawn(enemy, 10f);
            AdvanceUntil(() => enemy.State == when, when.ToString(), enemy);
            Player.health = 0f;
            Tick(Frame, enemy);
            Assert.AreEqual(EnemyState.Celebrating, enemy.State);

            var position = enemy.transform.position;
            Advance(5f, enemy);
            Assert.AreEqual(EnemyState.Celebrating, enemy.State);
            Assert.IsEmpty(Player.Hits, "쓰러진 플레이어를 더 때리지 않는다");
            Assert.AreEqual(position, enemy.transform.position, "제자리에서 환호한다");
            Assert.AreEqual(0, Slots.ReservedCount);
        }

        [Test]
        public void KillingBlow_IsTheLastHit()
        {
            Player.health = 5f;
            var enemy = CreateMelee();
            Spawn(enemy, 3f);
            AdvanceUntil(() => !Player.IsAlive, "플레이어가 쓰러짐", enemy);
            Advance(5f, enemy);
            Assert.AreEqual(1, Player.Hits.Count);
            Assert.AreEqual(EnemyState.Celebrating, enemy.State);
        }

        [Test]
        public void PlayerRemoved_EnemyStopsWithoutError()
        {
            var enemy = CreateMelee();
            Spawn(enemy, 3f);
            AdvanceUntil(() => enemy.State == EnemyState.Attacking, "공격 자리에 도착", enemy);
            Object.DestroyImmediate(Player.gameObject);
            Advance(2f, enemy);
            Assert.AreEqual(EnemyState.Celebrating, enemy.State);
        }

        [Test]
        public void CelebratingEnemy_CanStillBeKilledForGold()
        {
            var enemy = CreateMelee();
            Spawn(enemy, 10f);
            Player.health = 0f;
            AdvanceUntil(() => enemy.State == EnemyState.Celebrating, "환호", enemy);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.AreEqual(EnemyState.Dead, enemy.State);
            Assert.AreEqual(1, Events.Killed.Count);
        }
    }
}
