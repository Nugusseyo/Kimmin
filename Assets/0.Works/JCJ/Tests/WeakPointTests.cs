using NUnit.Framework;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>약점의 배율, 파괴, 여닫기, 본 따라가기와 방패.</summary>
    public sealed class WeakPointTests : EnemyTestBase
    {
        [Test]
        public void WeakPoint_AppliesMultiplierOnce_BreaksAndRestores()
        {
            var enemy = CreateEnemy();
            var weakPoint = AddWeakPoint(enemy, breakHealth: 5f);
            Spawn(enemy, 10f);

            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(20f, enemy.Health.Current, "배율 2가 한 번만 적용된다");
            Assert.IsTrue(weakPoint.IsBroken);
            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(20f, enemy.Health.Current, "부서진 약점은 더 맞지 않는다");

            enemy.Spawn(CreateContext());
            Assert.IsTrue(weakPoint.IsAlive, "다시 나오면 약점도 되살아난다");
        }

        [Test]
        public void BreakHealth_FollowsHealthScale()
        {
            var enemy = CreateEnemy();
            var weakPoint = AddWeakPoint(enemy, breakHealth: 5f);
            Spawn(enemy, 10f);
            enemy.Spawn(CreateContext(), new EnemyPower(3f));

            weakPoint.TakeDamage(new DamageInfo(12f));
            Assert.IsFalse(weakPoint.IsBroken, "체력이 3배면 부수는 데 드는 피해도 3배다");
            Assert.AreEqual(0.2f, weakPoint.BreakRatio, 0.001f);
            weakPoint.TakeDamage(new DamageInfo(3f));
            Assert.IsTrue(weakPoint.IsBroken);
        }

        [Test]
        public void OpenWeakPoint_CanBeHitOnlyOnceTheBodyCan()
        {
            var enemy = CreateEnemy(data => data.SpawnDuration = 1f);
            var hitbox = AddWeakPoint(enemy).GetComponent<Collider>();
            Spawn(enemy, 10f);
            Assert.IsFalse(hitbox.enabled, "등장하는 동안에는 약점도 맞지 않는다");
            Advance(1.1f, enemy);
            Assert.IsTrue(hitbox.enabled);

            enemy.Spawn(CreateContext());
            Assert.IsFalse(hitbox.enabled, "풀에서 다시 나올 때도 마찬가지다");
        }

        [Test]
        public void HiddenWeakPoint_IgnoresDamageUntilOpened()
        {
            var enemy = CreateEnemy();
            var weakPoint = AddWeakPoint(enemy, alwaysExposed: false);
            Spawn(enemy, 10f);
            AdvanceUntil(() => enemy.State == EnemyState.Approaching, "등장이 끝남", enemy);
            Assert.IsFalse(weakPoint.GetComponent<Collider>().enabled, "닫힌 약점이 총알을 막으면 안 된다");

            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(30f, enemy.Health.Current);
            Assert.IsEmpty(Events.WeakPointHits);

            weakPoint.Open();
            Assert.IsTrue(weakPoint.GetComponent<Collider>().enabled);
            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(20f, enemy.Health.Current);

            weakPoint.SetExposed(false);
            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(20f, enemy.Health.Current, "다시 닫으면 맞지 않는다");
        }

        [Test]
        public void DeathClosesWeakPoint_AndHitReportsBreakRatio()
        {
            var enemy = CreateEnemy();
            var weakPoint = AddWeakPoint(enemy, breakHealth: 10f);
            var ratio = -1f;
            weakPoint.Hit += w => ratio = w.BreakRatio;
            Spawn(enemy, 10f);

            weakPoint.TakeDamage(new DamageInfo(4f));
            Assert.AreEqual(0.6f, ratio, 0.001f);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.IsFalse(weakPoint.GetComponent<Collider>().enabled);
        }

        [Test]
        public void WeakPointHit_ReportsScaledDamageBreakAndKill()
        {
            var enemy = CreateEnemy();
            var weakPoint = AddWeakPoint(enemy, breakHealth: 8f);
            Spawn(enemy, 10f);

            weakPoint.TakeDamage(new DamageInfo(4f));
            weakPoint.TakeDamage(new DamageInfo(4f));
            weakPoint.Open();
            weakPoint.TakeDamage(new DamageInfo(99f, Vector3.one));

            var hits = Events.WeakPointHits;
            Assert.AreEqual(3, hits.Count);
            Assert.AreSame(enemy, hits[0].Enemy);
            Assert.AreEqual(8f, hits[0].Damage);
            Assert.AreEqual(weakPoint.transform.position, hits[0].Position, "맞은 위치를 모르면 약점의 위치를 쓴다");
            Assert.IsFalse(hits[0].Broke);
            Assert.IsTrue(hits[1].Broke, "내구도를 다 깎은 공격만 파괴로 알린다");
            Assert.IsTrue(hits[2].Killed);
            Assert.IsFalse(hits[2].Broke, "처치와 파괴를 함께 알리지 않는다");
            Assert.AreEqual(Vector3.one, hits[2].Position);
            Assert.IsEmpty(Events.BodyHits, "약점에 맞은 것을 몸통에 맞았다고 알리지 않는다");
            Assert.AreEqual(1, Events.Killed.Count);
        }

        [Test]
        public void Shield_AbsorbsDamageBeforeHealthAndReportsBlocked()
        {
            var enemy = CreateEnemy(data => data.MaxShield = 15f);
            var shield = AddShield(enemy);
            Spawn(enemy, 10f);

            shield.TakeDamage(new DamageInfo(10f));
            Assert.AreEqual(30f, enemy.Health.Current, "쉴드가 남아 있으면 체력은 그대로다");
            Assert.AreEqual(5f, enemy.Health.ShieldCurrent, 0.001f);
            enemy.Health.TakeDamage(new DamageInfo(10f));
            Assert.AreEqual(0f, enemy.Health.ShieldCurrent, "몸에 맞아도 쉴드가 먼저 깎인다");
            Assert.AreEqual(25f, enemy.Health.Current, 0.001f, "쉴드를 넘긴 피해만 체력에 들어간다");
            enemy.Health.TakeDamage(new DamageInfo(10f));
            Assert.AreEqual(15f, enemy.Health.Current, 0.001f, "쉴드가 깨진 뒤에는 체력이 깎인다");

            Assert.AreEqual(3, Events.BodyHits.Count);
            Assert.IsTrue(Events.BodyHits[0].Blocked);
            Assert.AreEqual(10f, Events.BodyHits[0].Damage, 0.001f, "쉴드에 들어간 피해도 그대로 알린다");
            Assert.IsTrue(Events.BodyHits[1].ShieldBroken, "쉴드를 다 깎은 공격만 파괴로 알린다");
            Assert.IsFalse(Events.BodyHits[2].Blocked);
            Assert.AreEqual(10f, Events.BodyHits[2].Damage);
        }

        [Test]
        public void Shield_KillThroughItStillGivesGold()
        {
            var enemy = CreateEnemy(data => data.MaxShield = 20f);
            var shield = AddShield(enemy);
            Spawn(enemy, 10f);

            shield.TakeDamage(new DamageInfo(100f));
            Assert.IsTrue(Events.BodyHits[0].Killed);
            Assert.IsTrue(Events.BodyHits[0].ShieldBroken);
            Assert.AreEqual(1, Events.Killed.Count);
            Assert.IsFalse(shield.IsAlive, "쓰러진 적의 방패는 더 맞지 않는다");
        }

        [Test]
        public void Shield_RestoresWithHealthScale()
        {
            var enemy = CreateEnemy(data => data.MaxShield = 20f);
            Spawn(enemy, 10f);
            enemy.Health.TakeDamage(new DamageInfo(8f));
            Assert.AreEqual(12f, enemy.Health.ShieldCurrent, 0.001f);

            enemy.Spawn(CreateContext(), new EnemyPower(3f));
            Assert.AreEqual(60f, enemy.Health.ShieldMax, "체력을 3배로 늘렸으면 쉴드도 3배다");
            Assert.AreEqual(60f, enemy.Health.ShieldCurrent);
            Assert.AreEqual(90f, enemy.Health.Current);
        }

        [TestCase(0.3f, 3f)]
        [TestCase(2f, 10f)]
        public void PassedOnDamage_ScalesKnockbackDownButNeverUp(float multiplier, float expected)
        {
            var info = new DamageInfo(10f, Vector3.one, Vector3.forward, 10f).Through(HitPart.Shield, multiplier);
            Assert.AreEqual(expected, info.Knockback, 0.001f);
            Assert.AreEqual(10f * multiplier, info.Amount, 0.001f);
            Assert.AreEqual(Vector3.forward, info.Direction);
            Assert.AreEqual(Vector3.one, info.PointOr(Vector3.zero));
        }

        [Test]
        public void FollowBone_KeepsPlaceOnMovingBoneAcrossRespawns()
        {
            var enemy = CreateEnemy();
            var bone = CreateChild(enemy.transform, "Bone");
            bone.localPosition = Vector3.up;
            var weakPoint = AddWeakPoint(enemy);
            weakPoint.transform.localPosition = new Vector3(0f, 1f, 0.5f);
            weakPoint.followBone = bone;
            Spawn(enemy, 10f);

            // 배치할 때 본에서 앞으로 0.5m였다. 본이 옮겨지고 돌면 그 앞을 따라가야 한다.
            bone.localPosition = new Vector3(1f, 2f, 0f);
            bone.localRotation = Quaternion.Euler(0f, 90f, 0f);
            weakPoint.SendMessage("LateUpdate");
            AssertPlace(new Vector3(1.5f, 2f, 0f), "본과 함께 옮겨지고 돌아야 한다");

            enemy.Spawn(CreateContext());
            weakPoint.SendMessage("LateUpdate");
            AssertPlace(new Vector3(1.5f, 2f, 0f), "움직이던 자세를 새 기준으로 삼으면 안 된다");

            void AssertPlace(Vector3 expected, string message) => Assert.AreEqual(0f,
                Vector3.Distance(expected, enemy.transform.InverseTransformPoint(weakPoint.transform.position)),
                0.001f, message);
        }

        private static EnemyShield AddShield(Enemy enemy)
        {
            var item = CreateChild(enemy.transform, "Shield").gameObject;
            item.AddComponent<BoxCollider>();
            return item.AddComponent<EnemyShield>();
        }
    }
}
