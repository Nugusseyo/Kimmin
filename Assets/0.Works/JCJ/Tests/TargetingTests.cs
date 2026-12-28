using System;
using NUnit.Framework;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>언제 맞고, 맞은 것을 어떻게 알리는지. 무기와 HUD를 만드는 팀원이 기대는 규칙이다.</summary>
    public sealed class TargetingTests : EnemyTestBase
    {
        [Test]
        public void AlwaysOpenWeakPoint_CannotBeHitWhileSpawning()
        {
            var enemy = CreateEnemy(data => data.SpawnDuration = 1f);
            var collider = AddWeakPoint(enemy).GetComponent<Collider>();
            Spawn(enemy, 10f);
            Assert.IsFalse(collider.enabled, "몸이 맞지 않는 동안에는 약점도 맞지 않는다");

            Advance(1.1f, enemy);
            Assert.IsTrue(collider.enabled);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.IsFalse(collider.enabled);
        }

        [Test]
        public void WeakPointDurability_FollowsHealthScale()
        {
            var enemy = CreateEnemy(data => data.MaxHealth = 1000f);
            var weakPoint = AddWeakPoint(enemy, breakHealth: 10f);
            enemy.transform.position = Vector3.forward * 10f;
            EnableLifecycle(enemy);
            enemy.Spawn(CreateContext(), new EnemyPower(3f));

            weakPoint.TakeDamage(new DamageInfo(15f));
            Assert.IsFalse(weakPoint.IsBroken, "체력을 3배로 늘렸으면 약점도 3배를 버틴다");
            Assert.AreEqual(0.5f, weakPoint.BreakRatio, 0.001f);
            weakPoint.TakeDamage(new DamageInfo(15f));
            Assert.IsTrue(weakPoint.IsBroken);
        }

        [Test]
        public void WeakPointHit_TellsWhichEnemy()
        {
            var enemy = CreateEnemy();
            var weakPoint = AddWeakPoint(enemy);
            Spawn(enemy, 10f);
            weakPoint.TakeDamage(new DamageInfo(1f));
            Assert.AreSame(enemy, Events.WeakPointHits[0].Enemy);
        }

        [Test]
        public void RetreatingEnemy_IsNoLongerTarget()
        {
            var enemy = CreateEnemy();
            Spawn(enemy, 10f);
            Advance(1f, enemy);
            enemy.Retreat();
            Assert.IsFalse(enemy.Health.IsAlive, "유도 무기가 달아나는 적을 계속 쫓으면 안 된다");
            Assert.IsEmpty(Events.Killed, "물러난 것은 처치가 아니다");
        }

        [Test]
        public void SubscriberError_DoesNotLeaveUndyingEnemy()
        {
            var enemy = CreateEnemy();
            Spawn(enemy, 10f);
            Action<BodyHitInfo> broken = _ => throw new InvalidOperationException();
            EnemyEvents.BodyHit += broken;
            try
            {
                Assert.Throws<InvalidOperationException>(() => enemy.Health.TakeDamage(new DamageInfo(999f)));
            }
            finally
            {
                EnemyEvents.BodyHit -= broken;
            }
            Assert.AreEqual(EnemyState.Dead, enemy.State, "다른 코드의 오류로 체력 0인 적이 살아남으면 안 된다");
            Assert.AreEqual(1, Events.Killed.Count);
        }

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(45f)]
        public void BodyWidth_DoesNotDependOnFacing(float angle)
        {
            var enemy = CreateEnemy();
            enemy.transform.SetPositionAndRotation(Vector3.forward * 10f, Quaternion.Euler(0f, angle, 0f));
            EnableLifecycle(enemy);
            enemy.Spawn(CreateContext());
            Assert.AreEqual(0.8f, enemy.BodyWidth, 0.001f);
            Assert.AreEqual(angle, enemy.transform.eulerAngles.y, 0.01f, "폭을 재고 나면 원래 방향을 본다");
        }

        [Test]
        public void Shout_ComesFromMuzzleAtTheMomentOfFiring()
        {
            var enemy = CreateShouter(out var view, out var announcer);
            view.PlayAttack();
            Assert.IsEmpty(Events.Attacked, "확성기를 앞으로 내밀기 전이다");
            announcer.source.position = new Vector3(1f, 2f, 3f);
            announcer.Tick(0.2f);
            Assert.IsEmpty(Events.Attacked);
            announcer.Tick(0.15f);
            Assert.AreEqual(1, Events.Attacked.Count);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), Events.Attacked[0].Position, "옮겨진 총구에서 소리가 퍼진다");
            announcer.Tick(1f);
            Assert.AreEqual(1, Events.Attacked.Count, "한 번 쏠 때 한 번만 알린다");
        }

        [Test]
        public void Shout_IsCancelledByDeath()
        {
            var enemy = CreateShouter(out var view, out var announcer);
            view.PlayAttack();
            enemy.Health.TakeDamage(new DamageInfo(999f));
            announcer.Tick(1f);
            Assert.IsEmpty(Events.Attacked, "쏘기 전에 쓰러진 적은 외치지 않는다");
        }

        private Enemy CreateShouter(out EnemyView view, out AttackAnnouncer announcer)
        {
            var enemy = CreateEnemy();
            view = enemy.gameObject.AddComponent<EnemyView>();
            view.visual = CreateChild(enemy.transform, "Visual");
            view.attackLead = 0.3f;
            announcer = enemy.gameObject.AddComponent<AttackAnnouncer>();
            announcer.kind = AttackKind.Shout;
            announcer.source = CreateChild(view.visual, "Muzzle");
            Spawn(enemy, 10f);
            return enemy;
        }
    }
}
