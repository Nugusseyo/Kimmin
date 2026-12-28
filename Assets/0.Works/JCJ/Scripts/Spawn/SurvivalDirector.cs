using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JCJ
{
    public enum SurvivalState { Idle, Running, Cleared, Failed }

    /// <summary>생존 시간, 스폰 시점, 보스 등장, 승패를 결정한다.</summary>
    public sealed class SurvivalDirector : MonoBehaviour
    {
        [SerializeField] internal SurvivalConfig config;
        [SerializeField] internal EnemySpawner spawner;
        [SerializeField] private bool playOnStart = true;

        private float spawnTimer;
        private bool bossSpawned;

        public event Action<Enemy> BossSpawned;
        public event Action Cleared;
        public event Action Failed;

        public SurvivalState State { get; private set; }
        public float Elapsed { get; private set; }
        public float Remaining => Mathf.Max(0f, config.Duration - Elapsed);

        private void Start()
        {
            if (playOnStart) Begin();
        }

        public void Begin()
        {
            spawner.DespawnAll();
            Elapsed = 0f;
            spawnTimer = 0f;
            bossSpawned = false;
            State = SurvivalState.Running;
        }

        /// <summary>테스트용으로 시간을 앞당긴다.</summary>
        internal void SkipTo(float time) => Elapsed = Mathf.Max(Elapsed, time);

        private void Update()
        {
            if (State != SurvivalState.Running) return;

            if (!spawner.IsTargetAlive)
            {
                State = SurvivalState.Failed;
                Failed?.Invoke();
                return;
            }

            Elapsed += Time.deltaTime;
            if (Elapsed >= config.Duration)
            {
                State = SurvivalState.Cleared;
                spawner.DespawnAll();
                Cleared?.Invoke();
                return;
            }

            var phase = config.PhaseAt(Elapsed);
            if (phase == null) return;
            if (!bossSpawned && config.BossPrefab && Elapsed >= config.BossTime) SpawnBoss();

            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;
            spawnTimer = phase.spawnInterval;
            spawner.Spawn(phase.Pick(Random.value), phase.healthMultiplier, phase.damageMultiplier);
        }

        private void SpawnBoss()
        {
            bossSpawned = true;
            var boss = spawner.Spawn(config.BossPrefab, ignoreLimit: true);
            if (boss) BossSpawned?.Invoke(boss);
        }
    }
}
