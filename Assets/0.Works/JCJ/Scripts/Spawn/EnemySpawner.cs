using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JCJ
{
    /// <summary>
    /// 적 생성과 풀 반납만 담당한다. 언제 무엇을 만들지는 SurvivalDirector가 정한다.
    /// 이 오브젝트의 앞(+Z)이 적이 오는 방향이다.
    /// </summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        // 같은 지점에서 이어 나와도 겹치지 않게 흩뜨리는 거리.
        private const float Scatter = 1.5f;

        [Tooltip("적이 조준할 위치. 자신이나 부모에 IDamageable이 있어야 한다")]
        [SerializeField] internal Transform targetPoint;
        [Tooltip("근접 공격을 대신 받는 엄폐물(IDamageable). 비우거나 부서지면 플레이어가 맞는다")]
        [SerializeField] internal GameObject cover;
        [Tooltip("일반 적은 이 중 무작위, 보스는 배열 가운데 지점에 나온다")]
        [SerializeField] internal Transform[] spawnPoints = Array.Empty<Transform>();
        [SerializeField, Min(1)] internal int maxAlive = 25;
        [Tooltip("적이 늘어서는 부채꼴의 각도")]
        [SerializeField, Range(10, 180)] private float arcDegrees = 100f;
        [SerializeField, Min(0.5f)] private float slotSpacing = 1.6f;
        [Tooltip("동시에 공격할 수 있는 근접 적의 수. 줄이 긴 원거리 적에는 영향이 없다")]
        [SerializeField, Min(1)] private int meleeSlots = 5;
        [SerializeField] internal EliteStats elite = new EliteStats { health = 3f, damage = 1.5f, gold = 4f, scale = 1.3f };
        [Tooltip("동시에 살아 있을 수 있는 정예의 수. 가득 차면 보통 적으로 나온다")]
        [SerializeField, Min(0)] internal int maxElites = 2;

        private PrefabPool<Enemy> enemies;
        private ProjectileLauncher projectiles;
        private EnemyContext context;
        private Action<Enemy> release;
        private float eliteChance;
        private int lastPoint;

        public int AliveCount => enemies?.ActiveCount ?? 0;
        public int ProjectileCount => projectiles?.ActiveCount ?? 0;
        public bool IsTargetAlive => context.HasTarget;
        /// <summary>활성 적 목록(사망 연출 중 포함). 자동 조준 무기는 IsAlive를 함께 확인한다.</summary>
        public Dictionary<Enemy, UnityEngine.Pool.ObjectPool<Enemy>>.KeyCollection ActiveEnemies => enemies.Active;
        /// <summary>날아오는 투사체 목록. 화면의 위험 표시가 쓴다.</summary>
        public Dictionary<EnemyProjectile, UnityEngine.Pool.ObjectPool<EnemyProjectile>>.KeyCollection ActiveProjectiles =>
            projectiles.Active;
        /// <summary>지금 웨이브의 적에 곱하는 배율.</summary>
        public EnemyPower Difficulty { get; private set; } = EnemyPower.Normal;
        /// <summary>보스가 떨어질 위치.</summary>
        public Vector3 BossPoint => spawnPoints[spawnPoints.Length / 2].position;

        private void Awake()
        {
            enemies = new PrefabPool<Enemy>(transform, maxAlive);
            projectiles = new ProjectileLauncher(transform, 64);
            release = enemies.Release;

            var target = targetPoint ? targetPoint.GetComponentInParent<IDamageable>() : null;
            if (target == null)
                Debug.LogError("EnemySpawner: Target Point 자신이나 부모에 JCJ.IDamageable이 필요합니다.", this);
            if (spawnPoints.Length == 0 || Array.Exists(spawnPoints, point => !point))
                Debug.LogError("EnemySpawner: Spawn Points가 비었습니다. 적이 나올 위치를 넣어 주세요.", this);
            var shelter = cover ? cover.GetComponentInChildren<IDamageable>() : null;
            if (cover && shelter == null)
                Debug.LogError("EnemySpawner: Cover에 JCJ.IDamageable이 필요합니다.", this);
            if (target == null) return;

            var center = targetPoint.position;
            center.y = 0f;
            context = new EnemyContext(targetPoint, target,
                new AttackSlots(center, transform.forward, arcDegrees, slotSpacing, meleeSlots), new EnemyCrowd(),
                projectiles, (prefab, position) => SpawnAt(prefab, position), shelter);
        }

        private void OnDestroy()
        {
            enemies?.Dispose();
            projectiles?.Dispose();
        }

        /// <summary>전투 중에 처음 만들며 끊기지 않도록 미리 만들어 둔다.</summary>
        public void Prewarm(Enemy prefab, int count)
        {
            if (prefab) enemies.Prewarm(prefab, count);
        }

        /// <summary>이후에 나오는 일반 적과 보스의 졸개에 적용할 배율. 졸개는 정예가 되지 않는다.</summary>
        public void SetDifficulty(in EnemyPower enemyPower, float chanceOfElite = 0f)
        {
            Difficulty = enemyPower;
            eliteChance = chanceOfElite;
        }

        /// <summary>무작위 스폰 지점에 생성한다. 최대 수를 넘으면 null.</summary>
        public Enemy Spawn(Enemy prefab)
        {
            if (AliveCount >= maxAlive || spawnPoints.Length == 0) return null;
            // 바로 전에 쓴 지점만 피해서 고른다.
            if (spawnPoints.Length > 1) lastPoint += Random.Range(1, spawnPoints.Length);
            lastPoint %= spawnPoints.Length;
            var scatter = Random.insideUnitCircle * Scatter;
            return SpawnAt(prefab, spawnPoints[lastPoint].position + new Vector3(scatter.x, 0f, scatter.y),
                Random.value < eliteChance && CountElites() < maxElites
                    ? Difficulty.AsElite(elite)
                    : Difficulty);
        }

        /// <summary>정해진 위치에 최대 수와 관계없이, 지금 웨이브의 난이도로 생성한다.</summary>
        public Enemy SpawnAt(Enemy prefab, Vector3 position) => SpawnAt(prefab, position, Difficulty);

        public Enemy SpawnAt(Enemy prefab, Vector3 position, in EnemyPower enemyPower)
        {
            if (!prefab || context.Target == null) return null;
            var enemy = enemies.Get(prefab, position, Quaternion.LookRotation(-transform.forward));
            enemy.Spawn(context, enemyPower);
            enemy.Finished += release;
            EnemyEvents.RaiseSpawned(new EnemySpawnedInfo(enemy, position));
            return enemy;
        }

        /// <summary>생존 시간이 끝났을 때 남은 적을 골드 없이 물러나게 한다.</summary>
        public void RetreatAll()
        {
            foreach (var enemy in enemies.Active) enemy.Retreat();
            projectiles.ReleaseAll();
        }

        /// <summary>처치 처리(골드) 없이 모든 적과 투사체를 바로 치운다.</summary>
        public void DespawnAll()
        {
            enemies?.ReleaseAll();
            projectiles?.ReleaseAll();
        }

        private int CountElites()
        {
            var count = 0;
            foreach (var enemy in enemies.Active)
                if (enemy.IsElite && enemy.IsAlive) count++;
            return count;
        }
    }
}
