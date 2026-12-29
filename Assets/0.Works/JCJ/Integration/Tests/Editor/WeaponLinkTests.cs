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
        public IEnumerator Woodpecker_BreaksShield_ThenDamagesHealth()
        {
            Spawner.DespawnAll();
            var tank = SpawnStill("Tank", Front);
            yield return Ready(tank);
            var health = tank.Health.Current;
            var weapon = Weapons.Weapons[(int)WeaponType.Woodpecker];
            Assert.Greater(tank.Health.ShieldCurrent, 0f);
            yield return Shoot((int)WeaponType.Woodpecker, tank.AttachPoint.position);

            Assert.AreEqual(0f, tank.Health.ShieldCurrent, "한 번만 쪼아도 쉴드가 없어진다");
            Assert.GreaterOrEqual(health - tank.Health.Current, weapon.Damage * weapon.PeckCount - 0.01f, "쪼는 피해가 모두 체력에 들어간다");
        }

        [UnityTest]
        public IEnumerator Sniper_IgnoresShield_IncludingPoison()
        {
            Spawner.DespawnAll();
            // 침 한 방에 쓰러지면 독이 깎는 것을 볼 수 없다.
            var tank = SpawnStill("Tank", Front, 10f);
            yield return Ready(tank);
            var health = tank.Health.Current;
            var shield = tank.Health.ShieldCurrent;
            yield return Shoot((int)WeaponType.BeeSniper, tank.AttachPoint.position);
            var hit = tank.Health.Current;
            Assert.Less(hit, health);
            yield return Until(() => tank.Health.Current < hit, 2f);

            Assert.Less(tank.Health.Current, hit, "독도 체력을 깎는다");
            Assert.AreEqual(shield, tank.Health.ShieldCurrent, "쉴드는 그대로다");
        }

        [UnityTest]
        public IEnumerator Sniper_HitsEnemyBehind_WhenPointedAt()
        {
            Spawner.DespawnAll();
            var front = SpawnStill("Shooter", new Vector3(0f, 0f, 3f), 10f);
            var back = SpawnStill("Shooter", new Vector3(0f, 0f, 14f), 10f);
            yield return Ready(front, back);
            // 총은 카메라보다 낮아서, 앞의 적 머리 위로 보이는 뒤쪽 적까지 가는 길을 앞의 적이 막는다.
            var head = back.AttachPoint.position;
            for (var step = 0; step < 40 && !SeesDirectly(back, head); step++) head += Vector3.up * 0.05f;
            Assert.IsTrue(SeesDirectly(back, head), "뒤쪽 적이 보이지 않는다");
            yield return Shoot((int)WeaponType.BeeSniper, head);

            Assert.Less(back.Health.Current, back.Health.Max, "가리킨 적이 맞는다");
            Assert.AreEqual(front.Health.Max, front.Health.Current, "앞의 적은 맞지 않는다");
        }

        private static bool SeesDirectly(Enemy enemy, Vector3 point)
        {
            var ray = Camera.main.ScreenPointToRay(Camera.main.WorldToScreenPoint(point));
            return Physics.Raycast(ray, out var hit, 100f) && hit.collider.GetComponentInParent<Enemy>() == enemy;
        }

        [UnityTest]
        public IEnumerator Shotgun_CountsEveryPelletOnce()
        {
            Listen();
            var shotgun = Weapons.Weapons[(int)WeaponType.HedgehogShotgun];
            shotgun.AddFlat(WeaponStatType.SpreadAngle, -shotgun.SpreadAngle);
            // 산탄을 다 맞을 때까지 살아 있어야 한 발씩 셀 수 있다.
            var enemy = SpawnStill("Shooter", Front, 10f);
            yield return Ready(enemy);
            yield return Shoot((int)WeaponType.HedgehogShotgun, enemy.AttachPoint.position);

            Assert.AreEqual(shotgun.ProjectileCount, bodyHits.Count);
            Assert.AreEqual(500f - shotgun.ProjectileCount * shotgun.Damage, enemy.Health.Current, 0.01f);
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
            Assert.AreEqual(200f - Weapons.Weapons[(int)WeaponType.DogCannon].Damage, near.Health.Current, 0.01f);
            Assert.AreEqual(200f, far.Health.Current);
        }

        [UnityTest]
        public IEnumerator Cannon_BarrageBlast_FollowsSpentGauge()
        {
            Listen();
            Spawner.DespawnAll();
            var hit = SpawnStill("Rusher", Front, 100f);
            var near = SpawnStill("Rusher", Front + new Vector3(1.5f, 0f, 1f), 100f);
            yield return Ready(hit, near);
            Assert.AreEqual(Weapons.Weapons[(int)WeaponType.DogCannon], Weapons.CurrentWeapon);
            Aim(hit.AttachPoint.position);
            Weapons.GetComponent<SkillGauge>().Add(70f);
            Weapons.GetComponent<UltimateSkill>().Execute();
            yield return Until(() => bodyHits.Count >= 4, 4f);

            // 두 마리가 하나씩 맞고, 터지며 서로에게도 한 번씩 번진다.
            var half = Weapons.Weapons[(int)WeaponType.DogCannon].Damage * 0.5f;
            Assert.AreEqual(2, HitsOn(hit));
            Assert.AreEqual(2, HitsOn(near));
            Assert.IsTrue(bodyHits.TrueForAll(info => Mathf.Approximately(info.Damage, half)), "절반만 쓰면 폭발도 절반이다");
            Assert.AreEqual(20f, Weapons.GetComponent<SkillGauge>().Current, 0.01f, "쓰고 남은 게이지는 그대로다");
        }

        private int HitsOn(Enemy enemy) =>
            bodyHits.FindAll(info => info.Enemy == enemy).Count + weakHits.FindAll(info => info.Enemy == enemy).Count;

        [UnityTest]
        public IEnumerator Sniper_PiercesOneMore_AfterUpgrade()
        {
            // 웨이브의 적이 둘 사이에 끼어들면 그 적이 대신 뚫린다.
            Spawner.DespawnAll();
            Listen();
            var sniper = Weapons.Weapons[(int)WeaponType.BeeSniper];
            // 약점이 있는 적은 침이 약점에 맞을 때가 있어, 독 피해가 첫 명중으로 읽힌다.
            var front = SpawnStill("Rusher", Front, 20f);
            var back = SpawnStill("Rusher", Front + Vector3.forward * 2f, 20f);
            var last = SpawnStill("Rusher", Front + Vector3.forward * 4f, 20f);
            var full = last.Health.Current;
            yield return Ready(front, back, last);
            yield return Shoot((int)WeaponType.BeeSniper, front.AttachPoint.position);
            Assert.AreEqual(sniper.HitDamage, FirstHitOn(front), 0.01f);
            Assert.AreEqual(sniper.HitDamage, FirstHitOn(back), 0.01f, "강화하지 않아도 한 명은 뚫는다");
            Assert.AreEqual(full, last.Health.Current);

            Shop.AddGold(5000);
            Buy(WeaponType.BeeSniper, UpgradeStat.PierceCount);
            yield return Until(() => sniper.CanExecute, 2f);
            yield return Shoot((int)WeaponType.BeeSniper, front.AttachPoint.position);
            Assert.AreEqual(sniper.HitDamage, FirstHitOn(last), 0.01f);
            var left = last.Health.Current;
            yield return Until(() => last.Health.Current < left, 2f);
            Assert.Less(last.Health.Current, left, "뚫고 지나간 적에게도 독이 쌓인다");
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
        public IEnumerator Woodpecker_ChainsToOneMore_AfterUpgrade()
        {
            // 씬이 켜질 때 나온 첫 웨이브의 적이 더 가까우면 새가 그쪽으로 간다.
            Spawner.DespawnAll();
            var hit = SpawnStill("Shooter", Front, 10f);
            var near = SpawnStill("Shooter", Front + Vector3.right * 2.5f, 10f);
            var far = SpawnStill("Shooter", Front + Vector3.right * 5f, 10f);
            yield return Ready(hit, near, far);
            yield return Shoot((int)WeaponType.Woodpecker, hit.AttachPoint.position);
            Assert.Less(hit.Health.Current, 500f);
            Assert.Less(near.Health.Current, 500f, "강화하지 않아도 한 명에게는 옮겨 간다");
            Assert.AreEqual(500f, far.Health.Current);

            Shop.AddGold(5000);
            Buy(WeaponType.Woodpecker, UpgradeStat.ChainTargets);
            yield return Shoot((int)WeaponType.Woodpecker, hit.AttachPoint.position);
            yield return Until(() => far.Health.Current < 500f, 3f);
            Assert.Less(far.Health.Current, 500f, "강화하면 한 명에게 더 날아간다");
        }

        [UnityTest]
        public IEnumerator Upgrades_StrengthenUltimate()
        {
            Shop.AddGold(200000);
            var all = (UltimatePerk[])System.Enum.GetValues(typeof(UltimatePerk));
            var granted = new HashSet<UltimatePerk>();
            foreach (var profile in Shop.profiles)
            {
                var perks = Weapons.Weapons[(int)profile.weapon].Perks;
                var bought = 0;
                foreach (var rule in profile.rules)
                {
                    var before = System.Array.FindAll(all, perks.Has).Length;
                    for (var level = 1; level <= rule.maxLevel; level++)
                    {
                        Buy(profile.weapon, rule.stat);
                        bought++;
                        Assert.AreEqual(bought / 5, perks.Stage, "다섯 번 강화할 때마다 한 단계 세진다");
                        Assert.AreEqual(before + (level == rule.maxLevel ? 1 : 0), System.Array.FindAll(all, perks.Has).Length,
                            $"{profile.displayName}의 {rule.title}은 끝까지 올렸을 때만 효과가 붙는다");
                    }
                }
                granted.UnionWith(System.Array.FindAll(all, perks.Has));
            }
            Assert.AreEqual(all.Length, granted.Count, "모든 효과가 어느 항목엔가 붙어 있다");
            yield return null;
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
