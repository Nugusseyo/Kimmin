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
        private float shieldTimer;
        private float bossArrival;
        private int nextBoss;
        private Enemy currentBoss;
        private bool bossWarned;

        /// <summary>웨이브가 바뀔 때 발생. 1부터 시작한다.</summary>
        public event Action<int> WaveChanged;
        /// <summary>보스가 떨어지기 시작할 때 발생. 경고는 EnemyEvents.BossMoment로 먼저 온다.</summary>
        public event Action<Enemy> BossSpawned;
        public event Action Cleared;
        public event Action Failed;

        public SurvivalState State { get; private set; }
        public float Elapsed { get; private set; }
        /// <summary>버텨야 하는 남은 시간. 끝이 없는 판이면 다음 보스가 나올 때까지 남은 시간이다.</summary>
        public float Remaining =>
            Mathf.Max(0f, (config.IsEndless ? config.BossAt(nextBoss).time : config.Duration) - Elapsed);
        public int Wave { get; private set; }
        /// <summary>다음 보스 등장까지 얼마나 왔는지(0~1). 마지막이 나온 뒤에는 1.</summary>
        public float BossProgress
        {
            get
            {
                var next = config.BossAt(nextBoss);
                if (!next.prefab) return 1f;
                var last = config.IsEndless && nextBoss > 0 ? config.BossAt(nextBoss - 1).time : 0f;
                return next.time > last ? Mathf.Clamp01((Elapsed - last) / (next.time - last)) : 1f;
            }
        }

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
            spawner.Prewarm(config.shieldEnemy, PrewarmCount);
            foreach (var boss in config.bosses)
                spawner.Prewarm(boss.prefab, 1);
            if (playOnStart) Begin();
        }

        /// <summary>처음부터 시작한다. 끝난 뒤 다시 불러 재시작할 수 있다.</summary>
        public void Begin()
        {
            spawner.DespawnAll();
            Elapsed = 0f;
            Wave = 0;
            spawnTimer = shieldTimer = 0f;
            nextBoss = 0;
            currentBoss = null;
            bossWarned = false;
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
            if (!config.IsEndless && Elapsed >= config.Duration)
            {
                State = SurvivalState.Cleared;
                spawner.RetreatAll();
                Cleared?.Invoke();
                return;
            }

            TickBoss();
            TickWave(deltaTime);
        }

        private bool HasLivingBoss => currentBoss && currentBoss.IsAlive;

        private void TickBoss()
        {
            // 앞 보스가 쓰러지기 전에는 다음을 경고하거나 내보내지 않는다.
            if (HasLivingBoss) return;

            var spawn = config.BossAt(nextBoss);
            if (!spawn.prefab) return;
            if (!bossWarned)
            {
                if (Elapsed < spawn.time - BossWarning) return;
                bossWarned = true;
                bossArrival = Elapsed + BossWarning;
                EnemyEvents.RaiseBossMoment(
                    new BossMomentInfo(BossMoment.Incoming, spawner.BossPoint, spawn.prefab.Data));
                return;
            }
            if (Elapsed < bossArrival) return;

            currentBoss = spawner.SpawnAt(spawn.prefab, spawner.BossPoint, config.BossPowerAt(nextBoss));
            nextBoss++;
            bossWarned = false;
            if (currentBoss) BossSpawned?.Invoke(currentBoss);
        }

        private void TickWave(float deltaTime)
        {
            var phase = config.PhaseAt(Elapsed);
            if (phase == null) return;

            var wave = config.WaveAt(Elapsed);
            if (wave != Wave) EnterWave(wave, phase);

            TickShieldEnemy(phase, deltaTime);
            spawnTimer -= deltaTime;
            if (spawnTimer > 0f) return;
            spawnTimer = phase.spawnInterval * (HasLivingBoss ? config.bossSpawnSlow : 1f);
            spawner.Spawn(phase.Pick(Random.value));
        }

        // 자리가 없어 못 나왔으면 자리가 나는 대로 나온다.
        private void TickShieldEnemy(SurvivalConfig.Phase phase, float deltaTime)
        {
            if (phase.shieldEnemyInterval <= 0f || !config.shieldEnemy) return;
            if (HasLivingBoss && config.BossAt(nextBoss - 1).pausesShieldEnemy) return;
            shieldTimer -= deltaTime;
            if (shieldTimer > 0f || CountShieldEnemies() >= config.maxShieldEnemies) return;
            if (spawner.Spawn(config.shieldEnemy)) shieldTimer = phase.shieldEnemyInterval;
        }

        private int CountShieldEnemies()
        {
            var count = 0;
            foreach (var enemy in spawner.ActiveEnemies)
                if (enemy.IsAlive && enemy.Data == config.shieldEnemy.Data) count++;
            return count;
        }

        private void EnterWave(int wave, SurvivalConfig.Phase phase)
        {
            Wave = wave;
            spawner.SetDifficulty(new EnemyPower(phase.healthMultiplier * config.HealthScale,
                phase.shieldMultiplier * config.HealthScale, phase.damageMultiplier * config.DamageScale,
                phase.goldMultiplier), phase.eliteChance);
            for (var i = 0; i < phase.openingCount; i++) spawner.Spawn(phase.Pick(Random.value));
            WaveChanged?.Invoke(wave);
        }
    }
}
