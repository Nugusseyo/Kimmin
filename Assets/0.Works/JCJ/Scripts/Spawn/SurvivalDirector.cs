using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JCJ
{
    public enum SurvivalState { Idle, Running, Cleared, Failed }

    /// <summary>생존 시간, 웨이브, 스폰 시점, 보스 등장, 승패를 결정한다.</summary>
    public sealed class SurvivalDirector : MonoBehaviour
    {
        private const float BossWarning = 3f;
        private const int PrewarmCount = 6;

        [SerializeField] internal SurvivalConfig config;
        [SerializeField] internal EnemySpawner spawner;
        [SerializeField] private bool playOnStart = true;

        private float spawnTimer;
        private float bossArrival;
        private bool bossWarned;
        private bool bossSpawned;

        /// <summary>웨이브가 바뀔 때 발생. 1부터 시작한다.</summary>
        public event Action<int> WaveChanged;
        /// <summary>보스가 떨어지기 시작할 때 발생. 경고는 EnemyEvents.BossMoment로 먼저 온다.</summary>
        public event Action<Enemy> BossSpawned;
        public event Action Cleared;
        public event Action Failed;

        public SurvivalState State { get; private set; }
        public float Elapsed { get; private set; }
        public float Remaining => Mathf.Max(0f, config.Duration - Elapsed);
        public int Wave { get; private set; }
        /// <summary>보스 등장까지 얼마나 왔는지(0~1). 나온 뒤에는 1.</summary>
        public float BossProgress => config.BossTime > 0f ? Mathf.Clamp01(Elapsed / config.BossTime) : 1f;

        private void Start()
        {
            if (!config || !spawner)
            {
                Debug.LogError("SurvivalDirector: Config와 Spawner를 넣어 주세요. 비어 있어 게임을 시작하지 않습니다.", this);
                return;
            }
            foreach (var phase in config.phases)
                foreach (var entry in phase.entries)
                    spawner.Prewarm(entry.prefab, PrewarmCount);
            spawner.Prewarm(config.BossPrefab, 1);
            if (playOnStart) Begin();
        }

        /// <summary>처음부터 시작한다. 끝난 뒤 다시 불러 재시작할 수 있다.</summary>
        public void Begin()
        {
            spawner.DespawnAll();
            Elapsed = 0f;
            Wave = 0;
            spawnTimer = 0f;
            bossWarned = bossSpawned = false;
            State = SurvivalState.Running;
        }

        /// <summary>테스트용으로 시간을 앞당긴다.</summary>
        internal void SkipTo(float time) => Elapsed = Mathf.Max(Elapsed, time);

        private void Update() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            if (State != SurvivalState.Running) return;

            if (!spawner.IsTargetAlive)
            {
                State = SurvivalState.Failed;
                Failed?.Invoke();
                return;
            }

            Elapsed += deltaTime;
            if (Elapsed >= config.Duration)
            {
                State = SurvivalState.Cleared;
                spawner.RetreatAll();
                Cleared?.Invoke();
                return;
            }

            TickBoss();
            TickWave(deltaTime);
        }

        private void TickBoss()
        {
            if (bossSpawned || !config.BossPrefab) return;
            if (!bossWarned)
            {
                if (Elapsed < config.BossTime - BossWarning) return;
                bossWarned = true;
                bossArrival = Elapsed + BossWarning;
                EnemyEvents.RaiseBossMoment(
                    new BossMomentInfo(BossMoment.Incoming, spawner.BossPoint, config.BossPrefab.Data));
                return;
            }
            if (Elapsed < bossArrival) return;
            bossSpawned = true;
            // 보스 수치는 EnemyData에 적은 그대로 쓰고 구간 배율은 곱하지 않는다.
            var boss = spawner.SpawnAt(config.BossPrefab, spawner.BossPoint,
                new EnemyPower(config.HealthScale, config.DamageScale));
            if (boss) BossSpawned?.Invoke(boss);
        }

        private void TickWave(float deltaTime)
        {
            var phase = config.PhaseAt(Elapsed);
            if (phase == null) return;

            var wave = config.WaveAt(Elapsed);
            if (wave != Wave) EnterWave(wave, phase);

            spawnTimer -= deltaTime;
            if (spawnTimer > 0f) return;
            spawnTimer = phase.spawnInterval;
            spawner.Spawn(phase.Pick(Random.value));
        }

        private void EnterWave(int wave, SurvivalConfig.Phase phase)
        {
            Wave = wave;
            spawner.SetDifficulty(new EnemyPower(phase.healthMultiplier * config.HealthScale,
                phase.damageMultiplier * config.DamageScale), phase.eliteChance);
            for (var i = 0; i < phase.openingCount; i++) spawner.Spawn(phase.Pick(Random.value));
            WaveChanged?.Invoke(wave);
        }
    }
}
