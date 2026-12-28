using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>투사체의 비행, 명중, 격추, 재사용.</summary>
    public sealed class ProjectileTests : EnemyTestBase
    {
        private EnemyProjectile prefab;

        [SetUp]
        public void SetUp() => prefab = CreateProjectile();

        [Test]
        public void Hit_DamagesOnceAndReturnsToPool()
        {
            var projectile = Fire();
            Advance(0.9f);
            Assert.IsEmpty(Player.Hits, "닿기 전에는 피해가 없다");
            Assert.IsTrue(projectile.IsAlive);

            Advance(5f);
            Assert.AreEqual(1, Player.Hits.Count, "한 발은 한 번만 맞는다");
            Assert.AreEqual(8f, Player.Hits[0].Amount);
            Assert.Less(Player.Hits[0].Direction.z, -0.9f, "날아온 방향을 알려 준다");
            Assert.IsFalse(projectile.IsAlive);
            Assert.AreEqual(0, Launcher.ActiveCount);
            Assert.IsEmpty(Events.ShotDown, "명중은 격추가 아니다");
        }

        [Test]
        public void ShotDown_RaisesEventOnceAndDealsNoDamage()
        {
            var projectile = Fire();
            Advance(0.5f);
            var position = projectile.transform.position;
            projectile.TakeDamage(new DamageInfo(0f));
            Assert.IsTrue(projectile.IsAlive, "피해 0으로는 터지지 않는다");

            projectile.TakeDamage(new DamageInfo(1f));
            projectile.TakeDamage(new DamageInfo(1f));
            Advance(5f);
            Assert.AreEqual(1, Events.ShotDown.Count);
            Assert.AreEqual(position, Events.ShotDown[0].Position);
            Assert.IsEmpty(Player.Hits, "격추한 투사체는 맞지 않는다");
            Assert.AreEqual(0, Launcher.ActiveCount);
        }

        [TestCase(4f, 0f)]
        [TestCase(-4f, 0f)]
        [TestCase(2f, 3f)]
        public void CurvedShot_SpreadsOutThenStillHits(float side, float up)
        {
            var bend = new Vector3(side, up);
            var projectile = Fire(bend);
            var widest = 0f;
            var last = Vector3.zero;
            AdvanceUntil(() =>
            {
                last = projectile.transform.position;
                var offset = new Vector2(last.x, last.y - 1f);
                widest = Mathf.Max(widest, offset.magnitude);
                return Player.Hits.Count > 0;
            }, "휘는 투사체가 명중");

            Assert.AreEqual(bend.magnitude, widest, 0.1f, "가운데에서 가장 넓게 벌어진다");
            Assert.AreEqual(0f, Vector3.Distance(Player.transform.position, last), 0.001f, "끝에는 조준점에 모인다");
        }

        [Test]
        public void MovingPlayer_IsFollowed()
        {
            Fire();
            Advance(0.5f);
            Player.transform.position = new Vector3(3f, 1f, 0f);
            Advance(2f);
            Assert.AreEqual(1, Player.Hits.Count);
            Assert.AreEqual(Player.transform.position, Player.Hits[0].PointOr(Vector3.zero));
        }

        [Test]
        public void PooledShot_IsAnnouncedEveryTimeAndFliesLikeNew()
        {
            var first = Fire(Vector3.right * 4f);
            Advance(0.5f);
            first.TakeDamage(new DamageInfo(1f));

            var second = Fire();
            Assert.AreSame(first, second, "풀에서 같은 투사체를 다시 써야 이 테스트가 의미 있다");
            Assert.AreEqual(2, Events.Fired.Count, "다시 쓴 투사체도 매번 알린다");
            Assert.IsTrue(second.IsAlive);

            Advance(0.5f);
            Assert.AreEqual(0f, second.transform.position.x, 0.001f, "이전에 휘던 값이 남으면 안 된다");
            Assert.IsEmpty(Player.Hits, "이전에 날아간 거리가 남으면 안 된다");
            Advance(1f);
            Assert.AreEqual(1, Player.Hits.Count);
        }

        [Test]
        public void ToughShot_ShrinksWithEachHitUntilShotDown()
        {
            Set(prefab, "maxHealth", 30f);
            prefab.transform.localScale = Vector3.one * 2f;
            var projectile = Fire();
            projectile.TakeDamage(new DamageInfo(10f));
            Assert.IsTrue(projectile.IsAlive, "체력이 남으면 계속 날아온다");
            Assert.AreEqual(2f / 3f, projectile.HealthRatio, 0.001f);
            var onceHit = projectile.transform.localScale.x;
            Assert.Less(onceHit, 2f, "맞으면 작아져 깎인 것이 보인다");

            projectile.TakeDamage(new DamageInfo(10f));
            Assert.Less(projectile.transform.localScale.x, onceHit);
            Assert.IsEmpty(Events.ShotDown);
            projectile.TakeDamage(new DamageInfo(10f));
            Assert.AreEqual(1, Events.ShotDown.Count, "체력만큼 맞아야 격추된다");
            Assert.AreEqual(2f, Events.ShotDown[0].Size, "터지는 크기는 원래 크기를 따른다");

            Assert.AreSame(projectile, Fire());
            Assert.AreEqual(1f, projectile.HealthRatio);
            Assert.AreEqual(2f, projectile.transform.localScale.x, "다시 나올 때는 원래 크기다");
        }

        [Test]
        public void GiantShot_FlashesWhenHitThenLooksNormal()
        {
            prefab = AssetDatabase.LoadAssetAtPath<EnemyProjectile>(
                "Assets/0.Works/JCJ/Prefabs/EnemyProjectile_Giant.prefab");
            var projectile = Fire();
            var visual = projectile.GetComponentInChildren<Renderer>();
            projectile.TakeDamage(new DamageInfo(1f));
            Assert.IsTrue(projectile.IsAlive, "약한 한 발로는 격추되지 않는다");
            Advance(Frame);
            Assert.IsTrue(visual.HasPropertyBlock(), "맞은 순간 번쩍인다");
            Advance(0.2f);
            Assert.IsFalse(visual.HasPropertyBlock(), "곧 원래 색으로 돌아온다");
        }

        [Test]
        public void PlayerDownBeforeImpact_TakesNoDamage()
        {
            Fire();
            Advance(0.5f);
            Player.health = 0f;
            Advance(2f);
            Assert.IsEmpty(Player.Hits);
            Assert.AreEqual(0, Launcher.ActiveCount, "맞힐 상대가 없어도 사라져야 한다");
        }

        [Test]
        public void PlayerRemovedInFlight_ProjectileDisappearsWithoutError()
        {
            Fire();
            Advance(0.5f);
            Object.DestroyImmediate(Player.gameObject);
            Advance(0.1f);
            Assert.AreEqual(0, Launcher.ActiveCount);
        }

        [Test]
        public void ReleaseAll_RemovesShotsSilently()
        {
            Fire();
            Fire();
            Advance(0.5f);
            Launcher.ReleaseAll();
            Advance(2f);
            Assert.AreEqual(0, Launcher.ActiveCount);
            Assert.IsEmpty(Player.Hits);
            Assert.IsEmpty(Events.ShotDown, "치운 것을 플레이어가 격추했다고 알리면 안 된다");
        }

        [Test]
        public void ShotRadius_CoversVisibleMeshAndGrowsWithDistance(
            [Values("EnemyProjectile", "EnemyProjectile_Sonic", "EnemyProjectile_Giant")] string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/0.Works/JCJ/Prefabs/{name}.prefab");
            float RadiusAt(float distance)
            {
                var projectile = Track(Object.Instantiate(asset, Player.transform.position + Vector3.forward * distance,
                    Quaternion.identity)).GetComponent<EnemyProjectile>();
                projectile.Launch(Player.transform, Player, 9f, 1f, Vector3.zero, _ => { });
                return projectile.GetComponent<SphereCollider>().radius;
            }

            var filter = asset.GetComponentInChildren<MeshFilter>();
            var visible = filter.sharedMesh.bounds.extents.x * filter.transform.localScale.x;
            Assert.Greater(RadiusAt(2f), visible, "보이는 것보다 넓게 맞아야 한다");
            Assert.Greater(RadiusAt(25f), RadiusAt(2f), "작게 보이는 먼 투사체일수록 넓게 맞아야 한다");
        }

        /// <summary>9m 앞에서 초속 9m로 쏜다. 1초 뒤에 닿는다.</summary>
        private EnemyProjectile Fire(Vector3 bend = default)
        {
            Launcher.Fire(prefab, new Vector3(0f, 1f, 9f), Player.transform, Player, 9f, 8f, bend);
            return Events.Fired[Events.Fired.Count - 1];
        }
    }
}
