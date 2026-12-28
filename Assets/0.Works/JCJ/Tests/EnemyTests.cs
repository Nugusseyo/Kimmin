using System.Collections.Generic;
using JCJ.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JCJ.Tests
{
    public sealed class EnemyTests
    {
        private sealed class FakeTarget : IDamageable
        {
            public bool IsAlive => true;
            public void TakeDamage(in DamageInfo info) { }
        }

        private readonly List<Object> created = new List<Object>();
        private readonly List<EnemyKilledInfo> kills = new List<EnemyKilledInfo>();
        private AttackSlots slots;
        private EnemyContext context;

        [SetUp]
        public void SetUp()
        {
            kills.Clear();
            EnemyEvents.Killed += OnKilled;
            slots = new AttackSlots(Vector3.zero, Vector3.forward, 80f, 1.6f);
            context = new EnemyContext(Track(new GameObject("Target")).transform, new FakeTarget(), slots, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            EnemyEvents.Killed -= OnKilled;
            foreach (var item in created)
                if (item) Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void Kill_RaisesGoldEventOnce()
        {
            var enemy = CreateEnemy();
            enemy.Spawn(context);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            enemy.Health.TakeDamage(new DamageInfo(999f));

            Assert.AreEqual(1, kills.Count);
            Assert.AreEqual(7, kills[0].Gold);
            Assert.AreEqual(0, slots.ReservedCount);
        }

        [Test]
        public void Respawn_RestoresHealthWithoutGoldAndClearsSubscribers()
        {
            var enemy = CreateEnemy();
            var died = 0;
            var despawned = 0;
            enemy.Spawn(context);
            enemy.Died += _ => died++;
            enemy.Despawned += _ => despawned++;
            enemy.Health.TakeDamage(new DamageInfo(10f));

            enemy.Spawn(context, 2f);
            Assert.AreEqual(0, kills.Count);
            Assert.AreEqual(1, despawned);
            Assert.AreEqual(60f, enemy.Health.Current);
            Assert.AreEqual(1, slots.ReservedCount);

            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.AreEqual(1, kills.Count);
            Assert.AreEqual(0, died);
        }

        [Test]
        public void WeakPoint_AppliesMultiplierOnce_BreaksAndRestores()
        {
            var enemy = CreateEnemy();
            var weakPoint = WeakPointPlacer.Create(enemy, Vector3.up);
            weakPoint.damageMultiplier = 2f;
            weakPoint.breakable = true;
            weakPoint.breakHealth = 5f;
            enemy.Spawn(context);

            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(20f, enemy.Health.Current);
            Assert.IsTrue(weakPoint.IsBroken);
            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(20f, enemy.Health.Current);

            enemy.Spawn(context);
            Assert.IsTrue(weakPoint.IsAlive);
        }

        [Test]
        public void HiddenWeakPoint_IgnoresDamageUntilOpened()
        {
            var enemy = CreateEnemy();
            var weakPoint = WeakPointPlacer.Create(enemy, Vector3.up);
            weakPoint.alwaysExposed = false;
            enemy.Spawn(context);

            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(30f, enemy.Health.Current);
            weakPoint.Open();
            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.AreEqual(20f, enemy.Health.Current);
        }

        [Test]
        public void DeathFreesWeakPoint_AndHitEventReportsBreakRatio()
        {
            var enemy = CreateEnemy();
            var weakPoint = WeakPointPlacer.Create(enemy, Vector3.up);
            weakPoint.breakable = true;
            weakPoint.breakHealth = 10f;
            var ratio = -1f;
            weakPoint.Hit += w => ratio = w.BreakRatio;
            enemy.Spawn(context);

            weakPoint.TakeDamage(new DamageInfo(4f));
            Assert.AreEqual(0.6f, ratio, 0.001f);
            enemy.Health.TakeDamage(new DamageInfo(999f));
            Assert.IsFalse(weakPoint.GetComponent<Collider>().enabled);
        }

        [Test]
        public void WeakPointHit_ReportsScaledDamageBreakAndKill()
        {
            var enemy = CreateEnemy();
            var weakPoint = WeakPointPlacer.Create(enemy, Vector3.up);
            weakPoint.breakable = true;
            weakPoint.breakHealth = 8f;
            enemy.Spawn(context);
            var hits = new List<WeakPointHitInfo>();
            void OnHit(WeakPointHitInfo info) => hits.Add(info);

            EnemyEvents.WeakPointHit += OnHit;
            try
            {
                weakPoint.TakeDamage(new DamageInfo(4f));
                weakPoint.TakeDamage(new DamageInfo(4f));
                weakPoint.Open();
                weakPoint.TakeDamage(new DamageInfo(99f, Vector3.one));
            }
            finally
            {
                EnemyEvents.WeakPointHit -= OnHit;
            }

            Assert.AreEqual(3, hits.Count);
            Assert.AreEqual(8f, hits[0].Damage);
            Assert.AreEqual(weakPoint.transform.position, hits[0].Position);
            Assert.IsFalse(hits[0].Broke);
            Assert.IsTrue(hits[1].Broke);
            Assert.IsTrue(hits[2].Killed);
            Assert.AreEqual(Vector3.one, hits[2].Position);
        }

        [TestCase(4f, 5)]
        [TestCase(12f, 10)]
        public void AttackSlots_MinimumOnlyWidensShortRows(float range, int expected)
        {
            var limited = new AttackSlots(Vector3.zero, Vector3.forward, 80f, 1.6f, 5);
            var attacking = 0;
            for (var i = 0; i < 12; i++)
                if (limited.Reserve(new object(), range, Vector3.zero, out _)) attacking++;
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
                if (!slots.Reserve(owner, 4f, Vector3.forward * 20f, out var point)) waiting++;
                Assert.IsTrue(points.Add(point));
            }
            Assert.Greater(waiting, 0);

            slots.Release(owners[0]);
            Assert.IsTrue(slots.Reserve(owners[7], 4f, Vector3.forward * 20f, out _));
            foreach (var owner in owners) slots.Release(owner);
            Assert.AreEqual(0, slots.ReservedCount);
        }

        [Test]
        public void PhaseAt_PicksLatestStartedPhase()
        {
            var config = Track(ScriptableObject.CreateInstance<SurvivalConfig>());
            var late = new SurvivalConfig.Phase { startTime = 45f };
            var early = new SurvivalConfig.Phase { startTime = 0f };
            config.phases = new[] { late, early };

            Assert.AreSame(early, config.PhaseAt(44.9f));
            Assert.AreSame(late, config.PhaseAt(45f));
        }

        [Test]
        public void Placer_FindsSurface_AndUndoRemovesWeakPoint()
        {
            var enemy = CreateEnemy();
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(enemy.transform, false);
            cube.transform.localScale = new Vector3(2f, 2f, 2f);

            var ray = new Ray(new Vector3(0.3f, 0.2f, 5f), Vector3.back);
            Assert.IsTrue(WeakPointPlacer.TryPickSurface(enemy, ray, out var point));
            Assert.AreEqual(1f, point.z, 0.001f);
            Assert.IsFalse(WeakPointPlacer.TryPickSurface(enemy, new Ray(Vector3.one * 9f, Vector3.up), out _));

            Undo.IncrementCurrentGroup();
            WeakPointPlacer.Create(enemy, point);
            Assert.AreEqual(1, enemy.GetComponentsInChildren<EnemyWeakPoint>().Length);
            Undo.PerformUndo();
            Assert.AreEqual(0, enemy.GetComponentsInChildren<EnemyWeakPoint>().Length);
        }

        [Test]
        public void PrefabWeakPoints_AreNotBuriedInHitbox()
        {
            var checkedCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab Enemy_", new[] { "Assets/0.Works/JCJ/Prefabs" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (!prefab.GetComponent<Enemy>()) continue;
                var enemy = Track(Object.Instantiate(prefab, Vector3.right * (500f + checkedCount * 50f), Quaternion.identity));
                Physics.SyncTransforms();
                foreach (var weakPoint in enemy.GetComponentsInChildren<EnemyWeakPoint>())
                {
                    var origin = weakPoint.transform.position + Vector3.forward * 15f;
                    Assert.IsTrue(Physics.Raycast(origin, Vector3.back, out var hit, 30f));
                    Assert.AreEqual(weakPoint.gameObject, hit.collider.gameObject, $"{prefab.name}/{weakPoint.name}");
                    checkedCount++;
                }
            }
            Assert.Greater(checkedCount, 0);
        }

        [Test]
        public void PrefabProps_LandOnGroundAndRestore()
        {
            var checkedCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab Enemy_", new[] { "Assets/0.Works/JCJ/Prefabs" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (!prefab.GetComponent<Enemy>()) continue;
                var enemy = Track(Object.Instantiate(prefab, Vector3.up * 3f, Quaternion.identity));
                foreach (var prop in enemy.GetComponentsInChildren<EnemyProp>())
                {
                    var position = prop.transform.localPosition;
                    prop.Drop(enemy.transform, 0f, 0.8f);
                    for (var i = 0; i < 60; i++) prop.Advance(1f / 60f);

                    var lowest = float.MaxValue;
                    foreach (var renderer in prop.GetComponentsInChildren<Renderer>())
                        lowest = Mathf.Min(lowest, renderer.bounds.min.y);
                    Assert.AreEqual(0f, lowest, 0.08f, $"{prefab.name}/{prop.transform.parent.name}");

                    prop.Restore();
                    Assert.AreEqual(position, prop.transform.localPosition);
                    checkedCount++;
                }
            }
            Assert.Greater(checkedCount, 0);
        }

        [Test]
        public void SoundCue_LimitsRateAndAvoidsRepeats()
        {
            var clips = new AudioClip[3];
            for (var i = 0; i < clips.Length; i++) clips[i] = AudioClip.Create($"c{i}", 16, 1, 44100, false);
            var cue = new SoundCue { clips = clips, minInterval = 0.1f };

            Assert.IsTrue(cue.TryNext(1f, out var last, out _));
            Assert.IsFalse(cue.TryNext(1.05f, out _, out _));
            for (var i = 2; i < 30; i++)
            {
                Assert.IsTrue(cue.TryNext(i, out var clip, out _));
                Assert.AreNotSame(last, clip);
                last = clip;
            }
            foreach (var clip in clips) Object.DestroyImmediate(clip);
        }

        [Test]
        public void SoundPrefabs_AreFullyWired()
        {
            var sounds = AssetDatabase.LoadAssetAtPath<EnemySounds>("Assets/0.Works/JCJ/Prefabs/EnemySounds.prefab");
            foreach (var cue in new[] { sounds.land, sounds.footstep, sounds.bossShout, sounds.shout,
                         sounds.bodyHit, sounds.weakPointHit, sounds.weakPointBreak })
            {
                Assert.IsNotEmpty(cue.clips);
                CollectionAssert.AllItemsAreNotNull(cue.clips);
            }
            foreach (var name in new[] { "Enemy_Shooter", "Enemy_Boss" })
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<MegaphoneShout>($"Assets/0.Works/JCJ/Prefabs/{name}.prefab"));
        }

        private void OnKilled(EnemyKilledInfo info) => kills.Add(info);

        private Enemy CreateEnemy()
        {
            var data = Track(ScriptableObject.CreateInstance<EnemyData>());
            data.MaxHealth = 30f;
            data.Gold = 7;
            var enemy = Track(new GameObject("Enemy")).AddComponent<Enemy>();
            enemy.data = data;
            return enemy;
        }

        private T Track<T>(T item) where T : Object
        {
            created.Add(item);
            return item;
        }
    }
}
