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
        private float restLeft;
        private int nextBoss;
        private int pendingWave;
        private Enemy currentBoss;
        private bool bossWarned;
        private bool clearAfterRest;
        private bool holdingWave;
        private bool bossRest;

        /// <summary>웨이브가 바뀔 때 발생. 1부터 시작한다.</summary>
        public event Action<int> WaveChanged;
        /// <summary>보스가 떨어지기 시작할 때 발생. 경고는 EnemyEvents.BossMoment로 먼저 온다.</summary>
        public event Action<Enemy> BossSpawned;
        /// <summary>보스를 잡아 남은 적이 물러날 때, 또는 웨이브를 비우고 쉴 때 발생.</summary>
        public event Action RestStarted;
        /// <summary>웨이브를 끝내서 골드를 줄 때 발생. 보스를 잡고 쉴 때는 웨이브가 끝나지 않았으므로 발생하지 않는다.</summary>
        public event Action<int> WaveRewarded;
        /// <summary>웨이브 시각이 지났는데 남은 적이 있어 정리를 시작할 때 발생.</summary>
        public event Action WaveHoldStarted;
        public event Action Cleared;
        public event Action Failed;

        public SurvivalState State { get; private set; }
        public float Elapsed { get; private set; }
        /// <summary>끝이 있는 판의 남은 시간. 끝이 없는 판이면 다음 보스가 나올 때까지 남은 시간이다.</summary>
        public float Remaining => State == SurvivalState.Cleared ? 0f
            : Mathf.Max(0f, (config.IsEndless ? config.BossAt(nextBoss).time : config.Duration) - Elapsed);
        public int Wave { get; private set; }
        /// <summary>지금 웨이브를 끝내면 주는 골드.</summary>
        public int WaveGold => config.WaveGoldAt(Wave);
        public bool IsResting => restLeft > 0f;
        /// <summary>보스 처치 뒤의 휴식인지. 웨이브 정리 뒤 휴식과 띠 문구를 가른다.</summary>
        public bool IsBossRest => bossRest;
        /// <summary>웨이브 시각이 지났지만 남은 적을 아직 쓰러뜨리지 못한 동안.</summary>
        public bool IsHoldingWave => holdingWave;
        public bool IsBossWavePending
        {
            get
            {
                if (pendingWave <= 0) return false;
                var next = config.BossAt(nextBoss);
                return next.prefab && config.WaveAt(next.time) == pendingWave;
            }
        }
        internal Enemy CurrentBoss => currentBoss;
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
            pendingWave = 0;
            currentBoss = null;
            bossWarned = false;
            restLeft = 0f;
            clearAfterRest = false;
            holdingWave = false;
            bossRest = false;
            State = SurvivalState.Running;
            // 튜토리얼처럼 시작만 하고 웨이브를 흘리지 않는 곳에서도 첫 웨이브의 난이도를 쓰게 한다.
            if (config.PhaseAt(0f) is { } first) SetDifficulty(first);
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

            if (restLeft > 0f)
            {
                restLeft -= deltaTime;
                if (restLeft > 0f) return;
                FinishRest();
                if (State != SurvivalState.Running) return;
            }

            if (currentBoss && !HasLivingBoss)
            {
                // 끝이 없는 판에는 마지막 보스가 없다.
                var lastBoss = !config.IsEndless && nextBoss >= config.bosses.Length;
                currentBoss = null;
                StartRest(lastBoss, config.RestTime, true);
                if (restLeft > 0f || State != SurvivalState.Running) return;
            }

            // 웨이브 시각이 지나도 남은 적은 계속 싸우고, 다 쓰러질 때까지 시계를 멈춘다.
            if (holdingWave)
            {
                if (HasLivingEnemies()) return;
                holdingWave = false;
                StartRest(false, config.WaveRestTime, false);
                if (restLeft > 0f) return;
            }

            // 살아 있는 보스가 있으면 시계를 멈춘다. 경고 3초는 보스가 나오기 전에만 흐른다.
            if (!HasLivingBoss)
                Elapsed += deltaTime;

            if (!HasLivingBoss && !TryEnterDueWave()) return;

            TickBoss();
            TickSpawns(deltaTime);
        }

        private bool TryEnterDueWave()
        {
            var phase = config.PhaseAt(Elapsed);
            if (phase == null) return true;

            var wave = config.WaveAt(Elapsed);
            if (wave == Wave) return true;
            if (Wave == 0)
            {
                EnterWave(wave, phase);
                return true;
            }

            pendingWave = wave;
            if (HasLivingEnemies())
            {
                holdingWave = true;
                WaveHoldStarted?.Invoke();
                return false;
            }
            StartRest(false, config.WaveRestTime, false);
            return restLeft <= 0f && State == SurvivalState.Running;
        }

        private void EnterPendingWave()
        {
            if (pendingWave <= 0) return;
            var phase = config.PhaseAt(Elapsed);
            if (phase != null) EnterWave(pendingWave, phase);
            pendingWave = 0;
        }

        private bool HasLivingEnemies()
        {
            foreach (var enemy in spawner.ActiveEnemies)
                if (enemy.IsAlive) return true;
            return false;
        }

        private void StartRest(bool clear, float duration, bool retreat)
        {
            clearAfterRest |= clear;
            bossRest = retreat;
            restLeft = Mathf.Max(0f, duration);
            if (retreat) spawner.RetreatAll();
            else WaveRewarded?.Invoke(WaveGold);
            RestStarted?.Invoke();
            if (restLeft > 0f) return;
            FinishRest();
        }

        private void FinishRest()
        {
            restLeft = 0f;
            bossRest = false;
            EnterPendingWave();
            if (!clearAfterRest) return;
            clearAfterRest = false;
            State = SurvivalState.Cleared;
            spawner.RetreatAll();
            Cleared?.Invoke();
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

        private void TickSpawns(float deltaTime)
        {
            var phase = config.PhaseAt(Elapsed);
            if (phase == null) return;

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
            SetDifficulty(phase);
            for (var i = 0; i < phase.openingCount; i++) spawner.Spawn(phase.Pick(Random.value));
            WaveChanged?.Invoke(wave);
        }

        private void SetDifficulty(SurvivalConfig.Phase phase) =>
            spawner.SetDifficulty(new EnemyPower(phase.healthMultiplier * config.HealthScale,
                phase.shieldMultiplier * config.HealthScale, phase.damageMultiplier * config.DamageScale,
                phase.goldMultiplier), phase.eliteChance);
    }
}
