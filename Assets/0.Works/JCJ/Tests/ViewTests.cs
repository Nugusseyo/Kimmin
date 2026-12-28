using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JCJ.Tests
{
    /// <summary>플레이어 눈에 보이는 적의 모습: 정예 표시, 공격 예고, 사망 연출, 풀에서 다시 나올 때의 초기화.</summary>
    public sealed class ViewTests : EnemyTestBase
    {
        private static readonly int Overlay = Shader.PropertyToID("_Overlay");
        private static readonly int Edge = Shader.PropertyToID("_Edge");
        private static readonly EnemyPower Elite =
            EnemyPower.Normal.AsElite(new EliteStats { health = 2f, damage = 1f, gold = 2f, scale = 1.3f });

        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        [Test]
        public void Elite_KeepsGoldOutlineWhileHitAndStunned()
        {
            var enemy = SpawnRusher(Elite, out var view);
            view.TickTint(0.01f);
            AssertGold(ColorOf(enemy, Edge));
            Assert.AreEqual(0f, ColorOf(enemy, Overlay).a, "평소에는 몸 색을 덮지 않는다");

            view.PlayHit();
            view.TickTint(0.01f);
            Assert.Greater(ColorOf(enemy, Overlay).a, 0.3f, "맞으면 번쩍인다");
            AssertGold(ColorOf(enemy, Edge));

            view.SetStunned(true);
            view.TickTint(0.2f);
            Assert.Greater(ColorOf(enemy, Overlay).b, ColorOf(enemy, Overlay).r, "기절하면 푸르다");
            AssertGold(ColorOf(enemy, Edge));
        }

        [Test]
        public void ReusedElite_LooksOrdinaryAgain()
        {
            var enemy = SpawnRusher(Elite, out var view);
            view.TickTint(0.01f);
            Kill(enemy, Vector3.forward * 6f);
            PlayFor(view, 0.3f);

            enemy.Spawn(CreateContext());
            view.TickTint(0.01f);
            Assert.IsFalse(Body(enemy).HasPropertyBlock(), "금색 외곽선이 남으면 보통 적이 정예로 보인다");
            Assert.AreEqual(Vector3.zero, view.visual.localPosition);
            Assert.AreEqual(Quaternion.identity, view.visual.localRotation);
        }

        [Test]
        public void Telegraph_ShowsTheBodyAndWarnsOnTheOutline()
        {
            var enemy = SpawnRusher(EnemyPower.Normal, out var view);
            view.BeginTelegraph(1f);
            var blinks = new int[2];
            var strongest = 0f;
            var rising = false;
            var last = 0f;
            for (var time = 0f; time < 0.995f; time += 0.01f)
            {
                view.TickTint(0.01f);
                Assert.LessOrEqual(ColorOf(enemy, Overlay).a, 0.4f, "몸을 짙게 덮으면 누구인지 알아볼 수 없다");
                var edge = ColorOf(enemy, Edge).a;
                strongest = Mathf.Max(strongest, edge);
                if (edge > last && !rising) blinks[time < 0.5f ? 0 : 1]++;
                rising = edge > last;
                last = edge;
            }
            Assert.Greater(strongest, 0.9f, "외곽선은 멀리서도 보이게 뚜렷이 붉어진다");
            Assert.Greater(last, 0.9f, "맞는 순간에 가장 진하다");
            Assert.Greater(blinks[1], blinks[0], "타격이 가까울수록 빨리 깜빡인다");
        }

        [Test]
        public void Telegraph_LeavesNoColorWhenFinishedOrInterrupted()
        {
            var enemy = SpawnRusher(EnemyPower.Normal, out var view);
            view.BeginTelegraph(1f);
            view.TickTint(0.6f);
            Assert.IsTrue(Body(enemy).HasPropertyBlock());
            view.EndTelegraph();
            view.TickTint(0.01f);
            Assert.IsFalse(Body(enemy).HasPropertyBlock(), "예고가 끝났다");

            view.BeginTelegraph(1f);
            view.TickTint(0.6f);
            view.PlayHit();
            Kill(enemy, Vector3.zero);
            for (var i = 0; i < 20; i++) view.TickTint(0.01f);
            Assert.IsFalse(Body(enemy).HasPropertyBlock(), "예고하다 맞아 죽어도 원래 색으로 쓰러진다");
        }

        [Test]
        public void HitFlash_ReturnsToOriginalColor()
        {
            var enemy = SpawnRusher(EnemyPower.Normal, out var view);
            view.PlayHit();
            view.TickTint(0.01f);
            Assert.IsTrue(Body(enemy).HasPropertyBlock());
            for (var i = 0; i < 10; i++) view.TickTint(0.01f);
            Assert.IsFalse(Body(enemy).HasPropertyBlock());
        }

        [Test]
        public void StrongHit_ThrowsTheBodyAwayFromThePlayer()
        {
            var weak = SpawnRusher(EnemyPower.Normal, out var weakView);
            var from = weak.transform.position;
            Kill(weak, Vector3.forward);
            Finish(weakView);
            Assert.AreEqual(0f, Flat(weakView.visual.position - from).magnitude, 0.01f, "약하게 맞으면 제자리에서 쓰러진다");

            var strong = SpawnRusher(EnemyPower.Normal, out var view);
            Kill(strong, Vector3.forward * 6f);
            PlayFor(view, 0.3f);
            Assert.Greater(view.visual.position.y, from.y + 0.5f, "공중으로 뜬다");
            Finish(view);
            Assert.Greater(view.visual.position.z, from.z + 2f, "플레이어 반대쪽으로 날아간다");
            Assert.AreEqual(from.y, view.visual.position.y, 0.05f, "땅 위에 떨어진다");
            Assert.Greater(view.visual.up.y, 0.99f, "거꾸로 박히지 않는다");
        }

        [Test]
        public void BlastFromBehind_DoesNotThrowTheBodyAtThePlayer()
        {
            var enemy = SpawnRusher(EnemyPower.Normal, out var view);
            var from = enemy.transform.position;
            Kill(enemy, (Vector3.back + Vector3.right) * 6f);
            Finish(view);
            Assert.GreaterOrEqual(view.visual.position.z, from.z - 0.01f);
            Assert.Greater(view.visual.position.x, from.x + 1f, "옆으로는 날아간다");
        }

        [Test]
        public void Boss_IsNeverThrown()
        {
            var boss = SpawnPrefab("Enemy_Boss", EnemyPower.Normal, out var view);
            var from = boss.transform.position;
            Kill(boss, Vector3.forward * 50f);
            Finish(view);
            Assert.AreEqual(0f, Flat(view.visual.position - from).magnitude, 0.01f);
        }

        [Test]
        public void DisabledEnemy_LeavesNoTweenBehind()
        {
            var enemy = SpawnRusher(EnemyPower.Normal, out var view);
            view.PlayHit();
            Kill(enemy, Vector3.forward * 6f);
            Assert.IsTrue(IsAnimating(view));
            enemy.gameObject.SetActive(false);
            Assert.IsFalse(IsAnimating(view));
            Assert.AreEqual(Vector3.one, view.visual.localScale);
        }

        [Test]
        public void WaitingEnemy_HopsInPlaceButWalkingEnemyDoesNot()
        {
            SpawnRusher(EnemyPower.Normal, out var view);
            Finish(view);
            view.SetMoving(true, 6f);
            view.TickIdle(10f);
            Assert.IsFalse(IsAnimating(view));
            view.SetMoving(false, 0f);
            view.TickIdle(10f);
            Assert.IsTrue(IsAnimating(view));
        }

        [Test]
        public void ShotDownFlyer_LiesFlatOnTheGroundBeforeItDisappears()
        {
            var enemy = SpawnPrefab("Enemy_Flyer", EnemyPower.Normal, out var view);
            // 나는 적은 플레이어 쪽으로 몸을 숙인다.
            enemy.transform.rotation = Quaternion.Euler(20f, 180f, 0f);
            Kill(enemy, Vector3.zero);
            var shrinkStart = enemy.Data.DeathDuration - 0.3f;
            PlayFor(view, shrinkStart - 0.15f);
            var landed = view.visual.position;
            Assert.Greater(view.visual.up.y, 0.99f, "숙인 각도로 땅에서 뜨지 않는다");
            Finish(view);
            Assert.AreEqual(landed, view.visual.position, "작아지기 전에 이미 땅에 떨어져 있어야 한다");
            Assert.Less(landed.y, enemy.transform.position.y - 2f);
            var dust = enemy.GetComponentInChildren<CrashDust>();
            Assert.IsTrue(dust.GetComponent<ParticleSystem>().isPlaying, "부딪힌 자리에 먼지가 인다");
            Assert.AreEqual(0f, dust.transform.position.y, 0.05f);
        }

        [Test]
        public void RetreatingEnemy_StopsSwingingAndRunsAtOnce([Values(0, 1, 4)] int framesIntoSwing)
        {
            var animator = StartSwing(framesIntoSwing, out var enemy);
            enemy.Retreat();
            Animate(animator, 4);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Move"), "선 채로 미끄러지며 달아난다");
        }

        [Test]
        public void EnemyKilledWhileSwinging_FallsInsteadOfFinishingTheSwing([Values(0, 1, 4)] int framesIntoSwing)
        {
            var animator = StartSwing(framesIntoSwing, out var enemy);
            Kill(enemy, Vector3.zero);
            Animate(animator, 12);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Die"));
        }

        [Test]
        public void FallingBoss_CanBeShotAsSoonAsItLands()
        {
            var boss = SpawnPrefab("Enemy_Boss", EnemyPower.Normal, out var view);
            var animator = boss.GetComponentInChildren<Animator>();
            var body = Array.FindAll(boss.GetComponentsInChildren<Collider>(), part => !part.GetComponent<EnemyWeakPoint>());
            Assert.IsNotEmpty(body);
            Assert.Greater(view.visual.position.y, 20f, "화면 위에서 떨어지기 시작한다");
            Assert.IsTrue(animator.GetBool("Telegraph"), "떨어지는 동안 확성기를 든다");

            for (var time = 0f; view.visual.localPosition.y > 0f; time += Frame)
            {
                Assert.Less(time, boss.Data.SpawnDuration, "등장이 끝나기 전에 착지한다");
                foreach (var part in body) Assert.IsFalse(part.enabled, "공중에 있을 때 빈 땅이 맞으면 안 된다");
                RunTweens(Frame);
            }
            RunTweens(Frame);
            foreach (var part in body) Assert.IsTrue(part.enabled, "땅에 선 보스는 바로 맞는다");
            foreach (var weakPoint in boss.WeakPoints)
                Assert.IsFalse(weakPoint.GetComponent<Collider>().enabled, "약점은 패턴이 열 때만 맞는다");
            Assert.IsFalse(animator.GetBool("Telegraph"));
            RunTweens(boss.Data.SpawnDuration);
            Assert.AreEqual(Vector3.one, view.visual.localScale);
            Assert.AreEqual(Vector3.zero, view.visual.localPosition);
        }

        [Test]
        public void Boss_FallsSlowlyOnlyWhenItDies()
        {
            var boss = SpawnPrefab("Enemy_Boss", EnemyPower.Normal, out _);
            var animator = boss.GetComponentInChildren<Animator>();
            Kill(boss, Vector3.zero);
            Assert.Less(animator.speed, 0.9f, "거인이 사람처럼 순식간에 넘어지면 무게가 느껴지지 않는다");
            boss.Spawn(CreateContext());
            Assert.AreEqual(1f, animator.speed, "다시 나온 보스는 평소처럼 움직인다");
        }

        [Test]
        public void BossMegaphone_StaysBelowTheTopHudWhileReady()
        {
            var boss = SpawnPrefab("Enemy_Boss", EnemyPower.Normal, out var view);
            view.visual.localPosition = Vector3.zero;
            // 공격 자리에 섰을 때의 위치.
            boss.transform.position = Vector3.forward * 17.7f;
            var animator = boss.GetComponentInChildren<Animator>();
            // 팔만 움직이는 동작이라 몸 동작 위에 얹는다.
            foreach (var pose in new[] { "Idle_Gun_Pointing", "Boss_Ready" })
                Array.Find(animator.runtimeAnimatorController.animationClips, clip => clip.name == pose)
                    .SampleAnimation(animator.gameObject, 0f);

            var camera = CreateObject("Camera").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(0.35f, 2.4f, -4f), Quaternion.Euler(3f, 0f, 0f));
            camera.fieldOfView = 60f;
            camera.aspect = 16f / 9f;
            var megaphone = boss.GetComponent<AttackAnnouncer>().source.parent.GetComponentInChildren<MeshFilter>();
            var top = 0f;
            foreach (var vertex in megaphone.sharedMesh.vertices)
                top = Mathf.Max(top, camera.WorldToViewportPoint(megaphone.transform.TransformPoint(vertex)).y);
            // 보스 체력바는 1080p 기준으로 화면 위 214픽셀에서 끝난다.
            Assert.Less(top, 1f - 214f / 1080f, "예고할 때 든 확성기가 보스 체력바에 가려진다");
        }

        /// <param name="frames">휘두르기 시작한 뒤 흐른 프레임. 0이면 아직 동작이 시작되지 않았다</param>
        private Animator StartSwing(int frames, out Enemy enemy)
        {
            enemy = SpawnRusher(EnemyPower.Normal, out var view);
            var animator = enemy.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Animate(animator, 6);
            view.PlayAttack();
            Animate(animator, frames);
            return animator;
        }

        private static void Animate(Animator animator, int frames)
        {
            for (var i = 0; i < frames; i++) animator.Update(0.05f);
        }

        private Enemy SpawnRusher(in EnemyPower power, out EnemyView view) =>
            SpawnPrefab("Enemy_Rusher", power, out view);

        private Enemy SpawnPrefab(string name, in EnemyPower power, out EnemyView view)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/0.Works/JCJ/Prefabs/{name}.prefab");
            var enemy = Track(Object.Instantiate(prefab)).GetComponent<Enemy>();
            enemy.transform.SetPositionAndRotation(Vector3.forward * 5f, Quaternion.LookRotation(Vector3.back));
            EnableLifecycle(enemy);
            enemy.Spawn(CreateContext(), power);
            view = enemy.GetComponent<EnemyView>();
            return enemy;
        }

        // 한 번에 큰 피해를 주면 그만큼 더 밀리므로, 방향 없는 피해로 거의 죽여 놓고 마지막 한 발만 민다.
        private static void Kill(Enemy enemy, Vector3 push)
        {
            enemy.Health.TakeDamage(new DamageInfo(enemy.Health.Max * 0.99f));
            enemy.Health.TakeDamage(new DamageInfo(enemy.Health.Max * 0.02f, null, push.normalized, push.magnitude));
        }

        // 편집 모드에서는 트윈이 저절로 흐르지 않는다. 테스트 어셈블리는 DOTween을 참조하지 않아 이름으로 부른다.
        private static void PlayFor(EnemyView view, float seconds) =>
            Type.GetType("DG.Tweening.DOTween, DOTween").GetMethod("Goto")
                .Invoke(null, new object[] { view.visual, seconds, true });

        // 등장 연출은 중간에 땅을 울리므로, 건너뛰지 않고 게임에서처럼 조금씩 흘린다.
        private static void RunTweens(float seconds)
        {
            var kind = Type.GetType("DG.Tweening.UpdateType, DOTween");
            Type.GetType("DG.Tweening.Core.TweenManager, DOTween")
                .GetMethod("Update", BindingFlags.Static | BindingFlags.NonPublic, null,
                    new[] { kind, typeof(float), typeof(float) }, null)
                .Invoke(null, new[] { Enum.Parse(kind, "Normal"), seconds, seconds });
        }

        private static void Finish(EnemyView view) => PlayFor(view, 100f);

        private static bool IsAnimating(EnemyView view) =>
            (bool)Type.GetType("DG.Tweening.DOTween, DOTween").GetMethod("IsTweening")
                .Invoke(null, new object[] { view.visual, false });

        private static Renderer Body(Enemy enemy) => enemy.GetComponentInChildren<SkinnedMeshRenderer>();

        private Color ColorOf(Enemy enemy, int property)
        {
            Body(enemy).GetPropertyBlock(block, 0);
            return block.GetColor(property);
        }

        private static void AssertGold(Color edge)
        {
            Assert.Greater(edge.a, 0.6f, "멀리서도 보이게 외곽선이 뚜렷하다");
            Assert.Greater(edge.r, edge.b * 2f, "금색이다");
            Assert.Greater(edge.g, edge.b * 2f, "금색이다");
        }

        private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0f, value.z);
    }
}
