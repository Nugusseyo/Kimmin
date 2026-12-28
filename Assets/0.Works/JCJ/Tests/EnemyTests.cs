using NUnit.Framework;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>적 하나의 등장, 피격, 처치, 재사용.</summary>
    public sealed class EnemyTests : EnemyTestBase
    {
        [Test]
        public void Kill_RaisesGoldEventOnce()
        {
            var enemy = CreateEnemy();
            Spawn(enemy, 10f);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            enemy.Health.TakeDamage(new DamageInfo(999f));

            Assert.AreEqual(1, Events.Killed.Count, "죽은 뒤에 또 맞아도 골드는 한 번만 준다");
            Assert.AreEqual(7, Events.Killed[0].Gold);
            Assert.AreEqual(0, Slots.ReservedCount, "죽으면 공격 자리를 돌려준다");
        }

        [Test]
        public void Respawn_RestoresHealthWithoutGoldAndClearsSubscribers()
        {
            var enemy = CreateEnemy();
            var died = 0;
            var despawned = 0;
            Spawn(enemy, 10f);
            enemy.Died += _ => died++;
            enemy.Despawned += _ => despawned++;
            enemy.Health.TakeDamage(new DamageInfo(10f));

            enemy.Spawn(CreateContext(), 2f);
            Assert.AreEqual(0, Events.Killed.Count, "재사용은 처치가 아니다");
            Assert.AreEqual(1, despawned);
            Assert.AreEqual(60f, enemy.Health.Current);
            Assert.AreEqual(1, Slots.ReservedCount);

            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.AreEqual(1, Events.Killed.Count);
            Assert.AreEqual(0, died, "이전에 구독한 무기가 다시 나온 적의 이벤트를 받으면 안 된다");
        }

        [Test]
        public void Body_CanBeHitOnlyWhileFighting()
        {
            var enemy = CreateEnemy(data => data.SpawnDuration = 1f);
            var body = enemy.GetComponentInChildren<BoxCollider>();
            Spawn(enemy, 10f);
            Assert.IsFalse(body.enabled, "등장하는 동안에는 맞지 않는다");

            Advance(1.1f, enemy);
            Assert.AreEqual(EnemyState.Approaching, enemy.State);
            Assert.IsTrue(body.enabled, "등장이 끝나면 맞는다");

            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.AreEqual(EnemyState.Dead, enemy.State);
            Assert.IsFalse(body.enabled, "쓰러진 몸이 뒤의 적을 가리면 안 된다");
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        [TestCase(float.NaN)]
        public void InvalidDamage_IsIgnored(float amount)
        {
            var enemy = CreateEnemy();
            Spawn(enemy, 10f);
            enemy.Health.TakeDamage(new DamageInfo(amount));

            Assert.AreEqual(30f, enemy.Health.Current);
            Assert.IsEmpty(Events.BodyHits, "들어가지 않은 피해는 알리지 않는다");
        }

        [Test]
        public void TurnedOff_LeavesFieldWithoutGold()
        {
            var enemy = CreateEnemy();
            var despawned = 0;
            Spawn(enemy, 10f);
            enemy.Despawned += _ => despawned++;
            Assert.AreEqual(1, Crowd.Count);

            enemy.gameObject.SetActive(false);
            Assert.AreEqual(EnemyState.Inactive, enemy.State);
            Assert.AreEqual(1, despawned, "붙어 있던 무기가 떨어질 수 있게 알린다");
            Assert.AreEqual(0, Slots.ReservedCount, "사라진 적이 자리를 차지하면 안 된다");
            Assert.AreEqual(0, Crowd.Count, "사라진 적이 길을 막으면 안 된다");
            Assert.IsEmpty(Events.Killed);
        }
    }
}
