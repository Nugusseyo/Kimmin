using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>실제 프리팹과 데이터가 바로 게임에 쓸 수 있는 상태인지 검사한다.</summary>
    public sealed class PrefabTests : EnemyTestBase
    {
        private const string Folder = "Assets/0.Works/JCJ/";
        private const string SystemPrefab = "EnemySystem";

        private static readonly string[] Enemies =
        {
            "Enemy_Rusher", "Enemy_Rusher_Worker", "Enemy_Shooter", "Enemy_Flyer", "Enemy_Tank", "Enemy_Boss",
        };
        private static readonly string[] Minions = Enemies.Where(name => name != "Enemy_Boss").ToArray();
        private static readonly string[] AllPrefabs = Enemies
            .Concat(new[] { "EnemyProjectile", "EnemyProjectile_Sonic", SystemPrefab }).ToArray();

        // 비워 두어도 되는 참조. 대신할 값이 있거나 씬에서 넣는다.
        private static readonly HashSet<string> Optional = new HashSet<string>
        {
            "AttackAnnouncer.source", "EnemyProp.liveEffect", "EnemyView.stunEffect", "EnemySounds.output",
            "WeakPointHud.viewCamera", "EnemySpawner.targetPoint", "EnemySpawner.cover",
        };

        [Test]
        public void Prefab_HasNoMissingScriptOrReference([ValueSource(nameof(AllPrefabs))] string name) =>
            Assert.IsEmpty(FindBrokenReferences(Load(name)));

        [Test]
        public void ReferenceCheck_NoticesWhatGoesMissing()
        {
            var copy = Track(Object.Instantiate(Load("Enemy_Shooter")));
            Assert.IsEmpty(FindBrokenReferences(copy));
            copy.GetComponent<ProjectileAttack>().muzzle = null;
            copy.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh = null;
            var broken = FindBrokenReferences(copy);
            Assert.AreEqual(2, broken.Count, string.Join("\n", broken));
        }

        [Test]
        public void EnemyData_IsInPlayableRange([ValueSource(nameof(Enemies))] string name)
        {
            var enemy = Load(name).GetComponent<Enemy>();
            var data = enemy.Data;
            Assert.IsNotEmpty(data.DisplayName);
            Assert.Greater(data.MaxHealth, 0f);
            Assert.Greater(data.Gold, 0, "처치하면 골드를 준다");
            Assert.Greater(data.MoveSpeed, 0f);
            Assert.Greater(data.Damage, 0f);
            Assert.GreaterOrEqual(data.TelegraphTime, enemy.GetComponent<EnemyView>().attackLead,
                "예고가 공격 동작의 앞부분보다 짧으면 동작이 끝나기 전에 맞는다");
            Assert.GreaterOrEqual(data.AttackRange, 1f);
            Assert.GreaterOrEqual(data.AttackInterval, 0.1f);
            Assert.GreaterOrEqual(data.DeathDuration, 0.5f, "쓰러지는 동작이 보일 시간이 있어야 한다");
            Assert.AreEqual(name == "Enemy_Boss", data.IsBoss);
        }

        [Test]
        public void EveryCollider_LeadsWeaponsToTheRightPart([ValueSource(nameof(Enemies))] string name)
        {
            foreach (var part in Load(name).GetComponentsInChildren<Collider>(true))
            {
                Assert.IsFalse(part.isTrigger, $"{part.name}: 무기는 트리거를 무시한다");
                var target = part.GetComponentInParent<IDamageable>(true);
                var expected = part.TryGetComponent<EnemyWeakPoint>(out _) ? typeof(EnemyWeakPoint)
                    : part.TryGetComponent<EnemyShield>(out _) ? typeof(EnemyShield)
                    : typeof(EnemyHealth);
                Assert.AreEqual(expected, target?.GetType(), $"{part.name}을 맞혔을 때 피해를 받는 부위");
            }
        }

        [Test]
        public void Animator_HasEveryParameterTheViewDrives([ValueSource(nameof(Enemies))] string name)
        {
            var controller = Load(name).GetComponentInChildren<Animator>(true).runtimeAnimatorController;
            if (controller is AnimatorOverrideController replaced) controller = replaced.runtimeAnimatorController;
            var parameters = ((AnimatorController)controller).parameters.Select(item => item.name).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "Attack", "Hit", "Die", "Moving", "Telegraph", "Cheer", "MoveSpeed" },
                parameters, "없는 파라미터는 오류 없이 무시되어 동작만 사라진다");
            if (name == "Enemy_Boss") CollectionAssert.Contains(parameters, "Stunned");
        }

        [Test]
        public void WeakPoints_FollowABoneOfTheirOwnBody([ValueSource(nameof(Enemies))] string name)
        {
            foreach (var weakPoint in Load(name).GetComponentsInChildren<EnemyWeakPoint>(true))
            {
                Assert.IsTrue(weakPoint.followBone, $"{weakPoint.label}: Follow Bone이 비면 몸이 움직여도 제자리에 남는다");
                Assert.IsTrue(weakPoint.followBone.IsChildOf(weakPoint.GetComponentInParent<Enemy>(true).transform));
                Assert.Greater(weakPoint.damageMultiplier, 1f, weakPoint.label);
                Assert.AreEqual(weakPoint.radius * 2f, weakPoint.transform.localScale.x, 0.001f,
                    $"{weakPoint.label}: 보이는 크기와 맞는 크기가 다르다");
            }
        }

        [Test]
        public void Boss_ChargeCanBeStoppedAndPatternsAreReady()
        {
            var boss = Load("Enemy_Boss");
            var patterns = boss.GetComponent<BossController>().patterns;
            CollectionAssert.AreEquivalent(boss.GetComponents<BossPattern>(), patterns, "붙인 패턴은 모두 목록에 있어야 쓰인다");
            var charge = boss.GetComponent<ChargePattern>();
            Assert.IsNotEmpty(charge.weakPoints);
            foreach (var weakPoint in charge.weakPoints)
            {
                Assert.IsTrue(weakPoint.breakable, $"{weakPoint.label}: 부술 수 없으면 차지를 막을 수 없다");
                Assert.IsFalse(weakPoint.alwaysExposed, $"{weakPoint.label}: 모을 때만 열려야 한다");
            }
            Assert.IsFalse(boss.GetComponent<SummonPattern>().minionPrefab.Data.IsBoss);
            Assert.IsTrue(boss.GetComponent<EnemyView>().stunEffect, "기절한 것이 눈에 보여야 한다");
            Assert.AreEqual(2, boss.GetComponent<BossFootsteps>().feet.Length);
            Assert.Less(boss.GetComponent<DeathImpact>().delay, boss.GetComponent<Enemy>().Data.DeathDuration,
                "사라지기 전에 땅에 쓰러져야 한다");
        }

        [Test]
        public void SurvivalConfig_EveryWaveIsPlayable()
        {
            var config = AssetDatabase.LoadAssetAtPath<SurvivalConfig>(Folder + "Data/SurvivalConfig.asset");
            Assert.IsNotEmpty(config.phases);
            Assert.AreEqual(0f, config.phases.Min(phase => phase.startTime), "시작하자마자 첫 웨이브가 있어야 한다");
            CollectionAssert.AllItemsAreUnique(config.phases.Select(phase => phase.startTime));
            for (var i = 0; i < config.phases.Length; i++)
            {
                var phase = config.phases[i];
                Assert.Less(phase.startTime, config.Duration, $"{i}번 구간은 게임이 끝날 때까지 오지 않는다");
                Assert.Greater(phase.spawnInterval, 0f);
                Assert.Greater(phase.healthMultiplier, 0f);
                Assert.Greater(phase.damageMultiplier, 0f);
                Assert.IsNotEmpty(phase.entries, $"{i}번 구간에 나올 적이 없다");
                foreach (var entry in phase.entries)
                {
                    Assert.IsTrue(entry.prefab, $"{i}번 구간에 빈 프리팹이 있다");
                    Assert.IsFalse(entry.prefab.Data.IsBoss, $"{i}번 구간의 졸개 목록에 보스가 있다");
                    Assert.Greater(entry.weight, 0f, $"{i}번 구간의 {entry.prefab.name}은 나오지 않는다");
                }
            }
            Assert.IsTrue(config.BossPrefab.Data.IsBoss);
            Assert.Less(config.BossTime + 3f, config.Duration, "보스와 싸울 시간이 있어야 한다");
            Assert.Greater(config.HealthScale, 0f);
            Assert.Greater(config.DamageScale, 0f);
        }

        [Test]
        public void EnemySystem_ComesReadyToPlay()
        {
            var system = Load(SystemPrefab);
            var spawner = system.GetComponentInChildren<EnemySpawner>(true);
            var director = system.GetComponentInChildren<SurvivalDirector>(true);
            Assert.AreSame(spawner, director.spawner);
            Assert.AreSame(spawner, system.GetComponentInChildren<WeakPointHud>(true).spawner);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<SurvivalConfig>(Folder + "Data/SurvivalConfig.asset"),
                director.config);
            Assert.Greater(spawner.spawnPoints.Length, 1);
            foreach (var point in spawner.spawnPoints)
                Assert.Greater(point.position.z, director.config.BossPrefab.Data.AttackRange, "적은 멀리 앞에서 나온다");
            Assert.IsTrue(system.GetComponentInChildren<EnemyEffects>(true));
            Assert.IsTrue(system.GetComponentInChildren<EnemySounds>(true));
            Assert.IsTrue(system.GetComponentInChildren<HitFeedbackHud>(true));
            Assert.IsTrue(system.GetComponentInChildren<HealthBarHud>(true));
        }

        [Test]
        public void MeleeEnemies_FiveFitInFrontOfPlayer(
            [Values("Enemy_Rusher", "Enemy_Rusher_Worker", "Enemy_Tank")] string name)
        {
            var settings = new SerializedObject(Load(SystemPrefab).GetComponent<EnemySpawner>());
            var slots = new AttackSlots(Vector3.zero, Vector3.forward, settings.FindProperty("arcDegrees").floatValue,
                settings.FindProperty("slotSpacing").floatValue, settings.FindProperty("meleeSlots").intValue);
            var enemy = Track(Object.Instantiate(Load(name))).GetComponent<Enemy>();
            enemy.Spawn(CreateContext());
            var room = new Footprint(enemy.BodyWidth * 0.5f);
            for (var i = 0; i < 5; i++)
                Assert.IsTrue(slots.Reserve(new object(), enemy.Data.AttackRange, room, Vector3.forward * 30f, out _),
                    $"{i + 1}번째 적이 공격하지 못하고 뒤에서 기다린다. 몸 폭 {enemy.BodyWidth:0.00}m");
        }

        [Test]
        public void Minion_WalksInAndDealsItsDamage([ValueSource(nameof(Minions))] string name)
        {
            var enemy = CreateSpawner().SpawnAt(Load(name).GetComponent<Enemy>(), Vector3.forward * 20f);
            AdvanceUntil(() => Player.Hits.Count == 2, "플레이어를 두 번 때림", enemy);
            foreach (var hit in Player.Hits) Assert.AreEqual(enemy.Data.Damage, hit.Amount, 0.001f);
            Assert.AreEqual(enemy.Data.AttackRange, DistanceToPlayer(enemy), enemy.Data.StrafeWidth + 0.3f,
                "정해진 거리에서 싸운다");
        }

        [Test]
        public void PrefabWeakPoints_AreNotBuriedInHitbox()
        {
            var checkedCount = 0;
            foreach (var name in Enemies)
            {
                var enemy = Track(Object.Instantiate(Load(name), Vector3.right * (500f + checkedCount * 50f),
                    Quaternion.identity));
                Physics.SyncTransforms();
                foreach (var weakPoint in enemy.GetComponentsInChildren<EnemyWeakPoint>())
                {
                    var origin = weakPoint.transform.position + Vector3.forward * 15f;
                    Assert.IsTrue(Physics.Raycast(origin, Vector3.back, out var hit, 30f));
                    Assert.AreEqual(weakPoint.gameObject, hit.collider.gameObject, $"{name}/{weakPoint.name}");
                    checkedCount++;
                }
            }
            Assert.Greater(checkedCount, 0);
        }

        [Test]
        public void PrefabProps_LandOnGroundAndRestore()
        {
            var checkedCount = 0;
            foreach (var name in Enemies)
            {
                var enemy = Track(Object.Instantiate(Load(name), Vector3.up * 3f, Quaternion.identity));
                foreach (var prop in enemy.GetComponentsInChildren<EnemyProp>())
                {
                    var position = prop.transform.localPosition;
                    prop.Drop(enemy.transform, 0f, 0.8f);
                    for (var i = 0; i < 60; i++) prop.Advance(1f / 60f);

                    var lowest = float.MaxValue;
                    foreach (var renderer in prop.GetComponentsInChildren<Renderer>())
                        lowest = Mathf.Min(lowest, renderer.bounds.min.y);
                    Assert.AreEqual(0f, lowest, 0.08f, $"{name}/{prop.transform.parent.name}");

                    prop.Restore();
                    Assert.AreEqual(position, prop.transform.localPosition);
                    checkedCount++;
                }
            }
            Assert.Greater(checkedCount, 0);
        }

        private static GameObject Load(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}Prefabs/{name}.prefab");
            Assert.IsNotNull(prefab, $"{name}.prefab이 없다");
            return prefab;
        }

        /// <returns>사라진 스크립트, 지워진 에셋을 가리키거나 비어 있으면 안 되는 참조, 그릴 것이 없는 렌더러</returns>
        private static List<string> FindBrokenReferences(GameObject root)
        {
            var broken = new List<string>();
            foreach (var item in root.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) > 0)
                    broken.Add($"{item.name}: 사라진 스크립트");

            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (!component) continue;
                var type = component.GetType();
                var isOurs = type.Assembly == typeof(Enemy).Assembly;
                var property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference
                        || property.objectReferenceValue) continue;
                    var field = $"{type.Name}.{property.propertyPath.Split('.')[0]}";
                    var isDeleted = property.objectReferenceEntityIdValue != default;
                    // m_로 시작하는 것은 UI의 부모 클래스가 가진 필드다.
                    var isRequired = isOurs && !Optional.Contains(field) && !property.name.StartsWith("m_");
                    if (isDeleted || isRequired) broken.Add($"{component.name}: {field}");
                }
            }

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                    : renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (renderer is not ParticleSystemRenderer && !mesh) broken.Add($"{renderer.name}: 메시가 없다");
                if (!renderer.sharedMaterial) broken.Add($"{renderer.name}: 머티리얼이 없다");
            }
            return broken;
        }
    }
}
