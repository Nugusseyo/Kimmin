using System.Collections;
using System.Collections.Generic;
using JJM.Shop;
using JYG.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JCJ.Integration.Tests
{
    /// <summary>JYG 무기의 명중이 적의 몸, 약점, 투사체에 정확히 전달되는지 확인한다.</summary>
    public sealed class WeaponLinkTests : GameSession
    {
        private static readonly Vector3 Front = new Vector3(0f, 0f, 9f);

        private readonly List<BodyHitInfo> bodyHits = new List<BodyHitInfo>();
        private readonly List<WeakPointHitInfo> weakHits = new List<WeakPointHitInfo>();

        private void Listen()
        {
            bodyHits.Clear();
            weakHits.Clear();
            EnemyEvents.BodyHit += bodyHits.Add;
            EnemyEvents.WeakPointHit += weakHits.Add;
        }

        [UnityTest]
        public IEnumerator Bullet_HitsBodyOnce_AndChargesSkill()
        {
            Listen();
            var enemy = SpawnStill("Shooter", Front);
            yield return Ready(enemy);
            yield return Shoot((int)WeaponType.CatRepeater, enemy.AttachPoint.position);

            Assert.AreEqual(1, bodyHits.Count);
            Assert.AreEqual(40f, enemy.Health.Current);
            Assert.Greater(Weapons.GetComponent<SkillGauge>().Current, 0f);
        }

        [UnityTest]
        public IEnumerator Bullet_HittingTank_DrainsShieldBeforeHealth()
        {
            Listen();
            var tank = SpawnStill("Tank", Front);
            yield return Ready(tank);
            var health = tank.Health.Current;
            var shield = tank.Health.ShieldCurrent;
            yield return Shoot((int)WeaponType.CatRepeater, tank.AttachPoint.position);

            Assert.AreEqual(1, bodyHits.Count);
            Assert.AreEqual(0, weakHits.Count);
            Assert.IsTrue(bodyHits[0].Blocked, "쉴드가 남아 있으면 파란 쉴드 피해로 알린다");
            Assert.AreEqual(health, tank.Health.Current, "쉴드가 남아 있으면 체력은 그대로다");
            Assert.AreEqual(shield - bodyHits[0].Damage, tank.Health.ShieldCurrent, 0.01f);
        }

        [UnityTest]
        public IEnumerator Shotgun_CountsEveryPelletOnce()
        {
            Listen();
            var shotgun = Weapons.Weapons[(int)WeaponType.HedgehogShotgun];
            shotgun.AddFlat(WeaponStatType.SpreadAngle, -shotgun.SpreadAngle);
            var enemy = SpawnStill("Shooter", Front);
            yield return Ready(enemy);
            yield return Shoot((int)WeaponType.HedgehogShotgun, enemy.AttachPoint.position);

            Assert.AreEqual(shotgun.ProjectileCount, bodyHits.Count);
            Assert.AreEqual(50f - shotgun.ProjectileCount * shotgun.Damage, enemy.Health.Current, 0.01f);
        }

        [UnityTest]
        public IEnumerator Cannon_BlastReachesNeighboursOnly()
        {
            Listen();
            var hit = SpawnStill("Shooter", Front, 4f);
            var near = SpawnStill("Shooter", Front + Vector3.right * 1.5f, 4f);
            var far = SpawnStill("Shooter", Front + Vector3.right * 6f, 4f);
            yield return Ready(hit, near, far);
            yield return Shoot((int)WeaponType.DogCannon, hit.AttachPoint.position);

            // 포물선으로 떨어지는 대포알은 확성기(약점)에 먼저 닿기도 하므로, 직접 맞은 적은 피해량 대신 횟수를 센다.
            Assert.AreEqual(1, HitsOn(hit), "직접 맞은 적은 폭발 피해를 겹쳐 받지 않는다");
            Assert.AreEqual(150f, near.Health.Current);
            Assert.AreEqual(200f, far.Health.Current);
        }

        private int HitsOn(Enemy enemy) =>
            bodyHits.FindAll(info => info.Enemy == enemy).Count + weakHits.FindAll(info => info.Enemy == enemy).Count;

        [UnityTest]
        public IEnumerator Sniper_PiercesOnlyAfterUpgrade()
        {
            // 웨이브의 적이 둘 사이에 끼어들면 그 적이 대신 뚫린다.
            Spawner.DespawnAll();
            Listen();
            var sniper = Weapons.Weapons[(int)WeaponType.BeeSniper];
            // 약점이 있는 적은 침이 약점에 맞을 때가 있어, 독 피해가 첫 명중으로 읽힌다.
            var front = SpawnStill("Rusher", Front, 20f);
            var back = SpawnStill("Rusher", Front + Vector3.forward * 2f, 20f);
            var full = back.Health.Current;
            yield return Ready(front, back);
            yield return Shoot((int)WeaponType.BeeSniper, front.AttachPoint.position);
            Assert.AreEqual(sniper.HitDamage, FirstHitOn(front), 0.01f);
            Assert.AreEqual(full, back.Health.Current);

            Shop.AddGold(5000);
            Buy(WeaponType.BeeSniper, UpgradeStat.PierceCount);
            yield return Shoot((int)WeaponType.BeeSniper, front.AttachPoint.position);
            Assert.AreEqual(sniper.HitDamage, FirstHitOn(back), 0.01f);
            var left = back.Health.Current;
            yield return Until(() => back.Health.Current < left, 2f);
            Assert.Less(back.Health.Current, left, "뚫고 지나간 적에게도 독이 쌓인다");
        }

        private float FirstHitOn(Enemy enemy) => bodyHits.Find(info => info.Enemy == enemy).Damage;

        [UnityTest]
        public IEnumerator Skunk_PoisonStaysAfterSpraying()
        {
            var enemy = SpawnStill("Shooter", new Vector3(0f, 0f, 5f), 10f);
            yield return Ready(enemy);
            yield return Shoot((int)WeaponType.SkunkSprayer, enemy.AttachPoint.position);
            var sprayed = enemy.Health.Current;
            Assert.Less(sprayed, 500f);
            yield return Until(() => enemy.Health.Current < sprayed, 2f);
            Assert.Less(enemy.Health.Current, sprayed, "분사를 멈춰도 독이 남아 있다");
        }

        [UnityTest]
        public IEnumerator Woodpecker_ChainsOnlyAfterUpgrade()
        {
            // 씬이 켜질 때 나온 첫 웨이브의 적이 더 가까우면 새가 그쪽으로 간다.
            Spawner.DespawnAll();
            var hit = SpawnStill("Shooter", Front, 10f);
            var near = SpawnStill("Shooter", Front + Vector3.right * 3f, 10f);
            yield return Ready(hit, near);
            yield return Shoot((int)WeaponType.Woodpecker, hit.AttachPoint.position);
            Assert.Less(hit.Health.Current, 500f);
            Assert.AreEqual(500f, near.Health.Current);

            Shop.AddGold(5000);
            Buy(WeaponType.Woodpecker, UpgradeStat.ChainTargets);
            yield return Shoot((int)WeaponType.Woodpecker, hit.AttachPoint.position);
            yield return Until(() => near.Health.Current < 500f, 3f);
            Assert.Less(near.Health.Current, 500f, "강화하면 둘레의 적에게도 새가 날아간다");
        }

        [UnityTest]
        public IEnumerator Woodpecker_KeepsPecking_ThenLeaves()
        {
            var enemy = SpawnStill("Shooter", Front, 10f);
            yield return Ready(enemy);
            var weapon = Weapons.Weapons[(int)WeaponType.Woodpecker];
            // Shoot는 새가 다 쪼고 떠날 때까지 기다린다.
            yield return Shoot((int)WeaponType.Woodpecker, enemy.AttachPoint.position);
            var total = 500f - enemy.Health.Current;
            Assert.GreaterOrEqual(total, weapon.Damage * weapon.PeckCount, "붙어 있는 동안 계속 쫀다");
            yield return Until(() => false, 1f);
            Assert.AreEqual(total, 500f - enemy.Health.Current, "시간이 지나면 새가 떠난다");
        }

        [UnityTest]
        public IEnumerator Laser_SpendsGauge_AndHits()
        {
            var enemy = SpawnStill("Shooter", Front, 10f);
            yield return Ready(enemy);
            var gauge = Weapons.GetComponent<SkillGauge>();
            gauge.Add(100f);
            Aim(enemy.AttachPoint.position);
            Weapons.GetComponent<LaserSkill>().Execute();
            yield return null;
            yield return null;

            Assert.AreEqual(0f, gauge.Current);
            Assert.AreEqual(100f, enemy.Health.Current);
        }

        [UnityTest]
        public IEnumerator EnemyProjectile_IsShotDownByBullets()
        {
            EnemyProjectile fired = null;
            var shotDown = 0;
            EnemyEvents.ProjectileFired += info => fired = info.Projectile;
            EnemyEvents.ProjectileShotDown += _ => shotDown++;
            Spawner.SpawnAt(LoadEnemy("Shooter"), new Vector3(0f, 0f, 13f));
            yield return Until(() => fired, 8f);
            Assert.IsNotNull(fired, "원거리 적이 쏘지 않았다");

            var cat = Weapons.Weapons[(int)WeaponType.CatRepeater];
            var nextShot = 0f;
            yield return Until(() =>
            {
                if (fired.gameObject.activeInHierarchy && Time.time >= nextShot)
                {
                    nextShot = Time.time + 0.143f;
                    Aim(fired.transform.position);
                    cat.Execute();
                }
                return shotDown > 0;
            }, 3f);

            Assert.AreEqual(1, shotDown);
            Assert.AreEqual(Player.Max, Player.Current);
        }
    }
}
