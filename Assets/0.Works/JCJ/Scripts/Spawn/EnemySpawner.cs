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
        [Tooltip("적이 조준할 위치. 자신이나 부모에 IDamageable이 있어야 한다")]
        [SerializeField] internal Transform targetPoint;
        [SerializeField] internal Transform[] spawnPoints = Array.Empty<Transform>();
        [SerializeField, Min(1)] internal int maxAlive = 25;
        [SerializeField, Range(10, 180)] private float arcDegrees = 80f;
        [SerializeField, Min(0.5f)] private float slotSpacing = 1.6f;
        [Tooltip("종류별로 동시에 공격할 수 있는 근접 적의 수. 줄이 긴 원거리 적에는 영향이 없다")]
        [SerializeField, Min(1)] private int meleeSlots = 5;

        private PrefabPool<Enemy> enemies;
        private ProjectileLauncher projectiles;
        private EnemyContext context;
        private Action<Enemy> release;

        public int AliveCount => enemies?.ActiveCount ?? 0;
        public int ProjectileCount => projectiles?.ActiveCount ?? 0;
        public bool IsTargetAlive => context.Target != null && context.TargetPoint && context.Target.IsAlive;
        /// <summary>활성 적 목록(사망 연출 중 포함). 자동 조준 무기는 IsAlive를 함께 확인한다.</summary>
        public Dictionary<Enemy, UnityEngine.Pool.ObjectPool<Enemy>>.KeyCollection ActiveEnemies => enemies.Active;

        private void Awake()
        {
            enemies = new PrefabPool<Enemy>(transform, maxAlive);
            projectiles = new ProjectileLauncher(transform, 64);
            release = enemies.Release;

            var target = targetPoint ? targetPoint.GetComponentInParent<IDamageable>() : null;
            if (target == null)
            {
                Debug.LogError("EnemySpawner: Target Point 자신이나 부모에 IDamageable이 필요합니다.", this);
                enabled = false;
                return;
            }

            var center = targetPoint.position;
            center.y = 0f;
            context = new EnemyContext(targetPoint, target,
                new AttackSlots(center, transform.forward, arcDegrees, slotSpacing, meleeSlots), projectiles, Summon);
        }

        private void OnDestroy()
        {
            enemies?.Dispose();
            projectiles?.Dispose();
        }

        /// <summary>무작위 스폰 지점에 생성한다. 최대 수를 넘으면 null.</summary>
        public Enemy Spawn(Enemy prefab, float healthMultiplier = 1f, float damageMultiplier = 1f,
            bool ignoreLimit = false)
        {
            if (spawnPoints.Length == 0) return null;
            var point = spawnPoints[Random.Range(0, spawnPoints.Length)];
            return SpawnAt(prefab, point.position, healthMultiplier, damageMultiplier, ignoreLimit);
        }

        public Enemy SpawnAt(Enemy prefab, Vector3 position, float healthMultiplier = 1f,
            float damageMultiplier = 1f, bool ignoreLimit = false)
        {
            if (!prefab || context.Target == null) return null;
            if (!ignoreLimit && enemies.ActiveCount >= maxAlive) return null;

            var enemy = enemies.Get(prefab, position, Quaternion.LookRotation(-transform.forward));
            enemy.Spawn(context, healthMultiplier, damageMultiplier);
            enemy.DeathFinished += release;
            return enemy;
        }

        /// <summary>처치 처리(골드) 없이 모든 적과 투사체를 치운다.</summary>
        public void DespawnAll()
        {
            enemies?.ReleaseAll();
            projectiles?.ReleaseAll();
        }

        private void Summon(Enemy prefab, Vector3 position) => SpawnAt(prefab, position);
    }
}
