using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace JCJ.Tests
{
    /// <summary>
    /// 적 테스트의 공통 준비와 정리. 에셋 없이 코드로 적을 만들고, 끝나면 모두 지운다.
    /// 편집 모드에서는 Update가 돌지 않으므로 시간은 Tick으로 직접 흘린다.
    /// </summary>
    public abstract class EnemyTestBase
    {
        /// <summary>한 번에 흘리는 시간(초).</summary>
        protected const float Frame = 0.05f;

        /// <summary>체력 3배, 피해 2배, 골드 4배, 크기 1.5배.</summary>
        protected static readonly EliteStats EliteStats =
            new EliteStats { health = 3f, damage = 2f, gold = 4f, scale = 1.5f };

        private readonly List<Object> created = new List<Object>();
        private readonly HashSet<EnemyProjectile> projectiles = new HashSet<EnemyProjectile>();
        private Random.State randomState;

        /// <summary>원점에서 +Z를 보고 서 있는 플레이어. 적은 +Z에서 온다.</summary>
        protected FakeHealth Player { get; private set; }
        protected AttackSlots Slots { get; private set; }
        protected EnemyCrowd Crowd { get; private set; }
        protected ProjectileLauncher Launcher { get; private set; }
        protected EventLog Events { get; private set; }

        [SetUp]
        public void PrepareBattlefield()
        {
            // 실패했을 때 다시 돌려도 같은 결과가 나오게 한다.
            randomState = Random.state;
            Random.InitState(1);
            EnemyEvents.Spawned += OnSpawned;
            EnemyEvents.ProjectileFired += OnFired;
            Events = new EventLog();
            Player = CreateHealth("Player", 1000f);
            Player.transform.position = Vector3.up;
            Slots = new AttackSlots(Vector3.zero, Vector3.forward, 80f, 1.6f);
            Crowd = new EnemyCrowd();
            Launcher = new ProjectileLauncher(CreateObject("Projectiles").transform, 8);
        }

        [TearDown]
        public void ClearBattlefield()
        {
            for (var i = created.Count - 1; i >= 0; i--) Remove(created[i]);
            created.Clear();
            projectiles.Clear();
            Events.Dispose();
            EnemyEvents.Spawned -= OnSpawned;
            EnemyEvents.ProjectileFired -= OnFired;
            Random.state = randomState;
        }

        protected T Track<T>(T item) where T : Object
        {
            created.Add(item);
            return item;
        }

        protected GameObject CreateObject(string name) => Track(new GameObject(name));

        protected static Transform CreateChild(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        protected FakeHealth CreateHealth(string name, float health)
        {
            var item = CreateObject(name).AddComponent<FakeHealth>();
            item.health = health;
            return item;
        }

        /// <summary>폭 0.8m, 키 2m의 몸통만 있는 적. 공격과 부위는 테스트에서 붙인다.</summary>
        protected Enemy CreateEnemy(Action<EnemyData> setup = null)
        {
            var data = Track(ScriptableObject.CreateInstance<EnemyData>());
            data.MaxHealth = 30f;
            data.Gold = 7;
            data.SpeedVariation = 0f;
            setup?.Invoke(data);

            var enemy = CreateObject("Enemy").AddComponent<Enemy>();
            enemy.data = data;
            var body = CreateChild(enemy.transform, "Hitbox").gameObject.AddComponent<BoxCollider>();
            body.center = Vector3.up;
            body.size = new Vector3(0.8f, 2f, 0.45f);
            return enemy;
        }

        /// <summary>3m 앞에 멈춰 0.5초 예고하고 5씩 때린 뒤 1초 쉬는 적.</summary>
        protected Enemy CreateMelee(Action<EnemyData> setup = null)
        {
            var enemy = CreateEnemy(data =>
            {
                data.Damage = 5f;
                data.AttackRange = 3f;
                data.TelegraphTime = 0.5f;
                data.AttackInterval = 1f;
                setup?.Invoke(data);
            });
            enemy.gameObject.AddComponent<MeleeAttack>();
            return enemy;
        }

        /// <summary>8m 앞에 멈춰 투사체를 쏘는 적.</summary>
        protected Enemy CreateShooter(Action<EnemyData> setup = null)
        {
            var enemy = CreateEnemy(data =>
            {
                data.Damage = 8f;
                data.AttackRange = 8f;
                data.TelegraphTime = 0.5f;
                data.AttackInterval = 1f;
                setup?.Invoke(data);
            });
            enemy.gameObject.AddComponent<ProjectileAttack>().projectilePrefab = CreateProjectile();
            return enemy;
        }

        protected EnemyProjectile CreateProjectile() =>
            CreateObject("Projectile Prefab").AddComponent<EnemyProjectile>();

        protected static EnemyWeakPoint AddWeakPoint(Enemy enemy, bool alwaysExposed = true, float breakHealth = 0f)
        {
            var weakPoint = CreateChild(enemy.transform, "WeakPoint").gameObject.AddComponent<EnemyWeakPoint>();
            weakPoint.transform.localPosition = new Vector3(0f, 1.5f, 0.5f);
            weakPoint.damageMultiplier = 2f;
            weakPoint.alwaysExposed = alwaysExposed;
            weakPoint.breakable = breakHealth > 0f;
            weakPoint.breakHealth = breakHealth;
            return weakPoint;
        }

        /// <summary>플레이어를 노리고 세 곳에서 적이 나오는 스포너.</summary>
        protected EnemySpawner CreateSpawner(Action<EnemySpawner> setup = null)
        {
            var spawner = CreateObject("Spawner").AddComponent<EnemySpawner>();
            spawner.targetPoint = Player.transform;
            spawner.spawnPoints = new Transform[3];
            for (var i = 0; i < 3; i++)
            {
                spawner.spawnPoints[i] = CreateObject($"SpawnPoint {i}").transform;
                spawner.spawnPoints[i].position = new Vector3((i - 1) * 10f, 0f, 30f);
            }
            setup?.Invoke(spawner);
            EnableLifecycle(spawner);
            return spawner;
        }

        protected EnemyContext CreateContext(IDamageable cover = null, Func<Enemy, Vector3, Enemy> summon = null) =>
            new EnemyContext(Player.transform, Player, Slots, Crowd, Launcher, summon, cover);

        /// <summary>스포너 없이 플레이어 앞 distance 미터에 등장시킨다.</summary>
        protected void Spawn(Enemy enemy, float distance, IDamageable cover = null)
        {
            enemy.transform.SetPositionAndRotation(Vector3.forward * distance, Quaternion.LookRotation(Vector3.back));
            EnableLifecycle(enemy);
            enemy.Spawn(CreateContext(cover));
        }

        /// <summary>편집 모드에서는 불리지 않는 Awake, OnEnable, OnDisable이 게임에서처럼 불리게 한다.</summary>
        protected static void EnableLifecycle(Component owner)
        {
            foreach (var behaviour in owner.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.runInEditMode = true;
        }

        /// <summary>적과 날아가는 투사체의 시간을 함께 한 번 흘린다.</summary>
        protected void Tick(float deltaTime, params Enemy[] enemies)
        {
            foreach (var enemy in enemies) enemy.Tick(deltaTime);
            foreach (var projectile in projectiles)
                if (projectile) projectile.Tick(deltaTime);
        }

        protected void Advance(float seconds, params Enemy[] enemies)
        {
            for (var i = Mathf.RoundToInt(seconds / Frame); i > 0; i--) Tick(Frame, enemies);
        }

        protected void Advance(float seconds, EnemySpawner spawner)
        {
            for (var i = Mathf.RoundToInt(seconds / Frame); i > 0; i--)
                Tick(Frame, new List<Enemy>(spawner.ActiveEnemies).ToArray());
        }

        /// <returns>조건이 이루어질 때까지 흐른 시간</returns>
        protected float AdvanceUntil(Func<bool> condition, string expected, params Enemy[] enemies)
        {
            const float limit = 60f;
            for (var time = 0f; time < limit; time += Frame)
            {
                if (condition()) return time;
                Tick(Frame, enemies);
            }
            Assert.Fail($"{limit}초가 지나도 일어나지 않음: {expected}");
            return limit;
        }

        /// <summary>UniTask로 기다리는 보스 패턴을 프레임 단위로 진행한다. 편집 모드의 기다림은 실제 시간으로 잰다.</summary>
        protected static void AdvanceTasks(int frames = 1)
        {
            var update = Array.Find(EditorApplication.update.GetInvocationList(),
                item => item.Method.DeclaringType == typeof(PlayerLoopHelper));
            Assert.IsNotNull(update, "UniTask가 편집 모드에서 도는 방식이 바뀌었다. 보스 테스트의 진행 방법을 고쳐야 한다");
            for (var i = 0; i < frames; i++) ((EditorApplication.CallbackFunction)update)();
        }

        /// <summary>인스펙터에서만 넣는 값을 바꾼다.</summary>
        protected static void Set(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            Assert.IsNotNull(property, $"{target.GetType().Name}에 {field} 필드가 없다");
            if (property.propertyType == SerializedPropertyType.Integer) property.intValue = (int)value;
            else property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>플레이어 발밑까지의 수평 거리.</summary>
        protected static float DistanceToPlayer(Component item)
        {
            var position = item.transform.position;
            position.y = 0f;
            return position.magnitude;
        }

        private static void OnSpawned(EnemySpawnedInfo info) => EnableLifecycle(info.Enemy);

        private void OnFired(ProjectileFiredInfo info)
        {
            projectiles.Add(info.Projectile);
            EnableLifecycle(info.Projectile);
        }

        private static void Remove(Object item)
        {
            // 풀은 남은 것을 Object.Destroy로 지우는데 편집 모드에서는 쓸 수 없다. 먼저 지워 두면 건너뛴다.
            if (item is GameObject owner && owner && owner.TryGetComponent<EnemySpawner>(out _))
                while (owner.transform.childCount > 0) Object.DestroyImmediate(owner.transform.GetChild(0).gameObject);
            if (item) Object.DestroyImmediate(item);
        }
    }
}
