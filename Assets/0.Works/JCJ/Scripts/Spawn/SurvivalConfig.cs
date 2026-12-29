using System;
using UnityEngine;

namespace JCJ
{
    [CreateAssetMenu(menuName = "JCJ/Survival Config")]
    public sealed class SurvivalConfig : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public Enemy prefab;
            [Min(0)] public float weight;
        }

        [Serializable]
        public sealed class Phase
        {
            [Min(0)] public float startTime;
            [Tooltip("구간이 시작될 때 한꺼번에 나오는 수")]
            [Min(0)] public int openingCount;
            [Min(0.1f)] public float spawnInterval = 2f;
            [Min(0.1f)] public float healthMultiplier = 1f;
            [Tooltip("쉴드에 곱하는 배율. 체력과 따로 키워, 뒤로 갈수록 쉴드를 다루는 무기가 필요하게 한다")]
            [Min(0.1f)] public float shieldMultiplier = 1f;
            [Min(0.1f)] public float damageMultiplier = 1f;
            [Min(0.1f)] public float goldMultiplier = 1f;
            [Tooltip("일반 적이 정예로 나올 확률")]
            [Range(0, 1)] public float eliteChance;
            [Tooltip("쉴드 적이 뽑기와 관계없이 반드시 나오는 간격(초). 0이면 따로 나오지 않는다")]
            [Min(0)] public float shieldEnemyInterval;
            public Entry[] entries = Array.Empty<Entry>();

            /// <param name="roll">0~1 사이의 난수</param>
            public Enemy Pick(float roll)
            {
                var total = 0f;
                foreach (var entry in entries) total += entry.weight;

                var remaining = roll * total;
                Enemy last = null;
                foreach (var entry in entries)
                {
                    if (!entry.prefab || entry.weight <= 0f) continue;
                    last = entry.prefab;
                    remaining -= entry.weight;
                    if (remaining <= 0f) break;
                }
                return last;
            }
        }

        /// <summary>적어 둔 구간과 보스를 다 쓴 뒤에 이어지는 규칙. 마지막 구간이 웨이브마다 조금씩 강해진다.</summary>
        [Serializable]
        public sealed class EndlessGrowth
        {
            [Header("웨이브마다 곱하는 배율")]
            [Tooltip("웨이브 하나의 길이(초)")]
            [Min(1)] public float waveLength = 40f;
            [Min(1)] public float health = 1.1f;
            [Min(1)] public float shield = 1.16f;
            [Min(1)] public float damage = 1.07f;
            [Min(1)] public float gold = 1.03f;
            [Range(0.5f, 1)] public float spawnInterval = 0.96f;
            [Min(0.1f)] public float minSpawnInterval = 0.85f;
            [Range(0.5f, 1)] public float shieldEnemyInterval = 0.92f;
            [Min(0.1f)] public float minShieldEnemyInterval = 6f;
            [Header("웨이브마다 더하는 정예 확률")]
            [Range(0, 1)] public float eliteChance = 0.015f;
            [Range(0, 1)] public float maxEliteChance = 0.3f;

            [Header("보스. 목록을 처음부터 되풀이하고, 한 바퀴 돌 때마다 강해진다")]
            [Tooltip("마지막 보스 뒤로 다음 보스가 나오는 간격(초)")]
            [Min(1)] public float bossInterval = 120f;
            [Min(1)] public float bossHealth = 2.4f;
            [Min(1)] public float bossDamage = 1.4f;
            [Min(1)] public float bossGold = 1.5f;

            /// <param name="steps">마지막 구간 뒤로 지난 웨이브 수</param>
            internal Phase Grow(Phase last, int steps) => new Phase
            {
                startTime = last.startTime + waveLength * steps,
                openingCount = last.openingCount,
                spawnInterval = Shrink(last.spawnInterval, spawnInterval, minSpawnInterval, steps),
                healthMultiplier = last.healthMultiplier * Mathf.Pow(health, steps),
                shieldMultiplier = last.shieldMultiplier * Mathf.Pow(shield, steps),
                damageMultiplier = last.damageMultiplier * Mathf.Pow(damage, steps),
                goldMultiplier = last.goldMultiplier * Mathf.Pow(gold, steps),
                eliteChance = Mathf.Max(last.eliteChance, Mathf.Min(maxEliteChance, last.eliteChance + eliteChance * steps)),
                shieldEnemyInterval = last.shieldEnemyInterval > 0f
                    ? Shrink(last.shieldEnemyInterval, shieldEnemyInterval, minShieldEnemyInterval, steps)
                    : 0f,
                entries = last.entries,
            };

            private static float Shrink(float value, float ratio, float min, int steps) =>
                Mathf.Min(value, Mathf.Max(min, value * Mathf.Pow(ratio, steps)));
        }

        [Serializable]
        public struct BossSpawn
        {
            [Min(0)] public float time;
            public Enemy prefab;
            [Tooltip("이 보스가 살아 있는 동안 Shield Enemy가 따로 나오지 않는다. 보스가 직접 부르는 적은 그대로 나온다")]
            public bool pausesShieldEnemy;
        }

        [field: Tooltip("0이면 끝이 없고, 쓰러질 때까지 이어진다. 0보다 크면 마지막 보스를 잡았을 때 이긴다")]
        [field: SerializeField, Min(0)] public float Duration { get; internal set; } = 300f;
        [field: Tooltip("보스를 잡은 뒤 쉬는 시간(초)")]
        [field: SerializeField, Min(0)] public float RestTime { get; internal set; } = 6f;
        [field: Tooltip("웨이브의 적을 모두 쓰러뜨린 뒤 쉬는 시간(초)")]
        [field: SerializeField, Min(0)] public float WaveRestTime { get; internal set; } = 5f;
        [Header("웨이브를 끝낼 때마다 주는 골드")]
        [Tooltip("첫 웨이브를 끝냈을 때 주는 양")]
        [SerializeField, Min(0)] internal int waveGold;
        [Tooltip("웨이브가 하나 지날 때마다 더 주는 양. 소수면 줄 때 버림한다")]
        [SerializeField, Min(0)] internal float waveGoldStep = 2.5f;
        [SerializeField] internal BossSpawn[] bosses = Array.Empty<BossSpawn>();
        [Tooltip("보스가 살아 있는 동안 등장 간격에 곱하는 배율. 1보다 크면 졸개가 덜 나온다")]
        [SerializeField, Min(1)] internal float bossSpawnSlow = 1f;
        [Tooltip("구간의 Shield Enemy Interval마다 나오는 적")]
        [SerializeField] internal Enemy shieldEnemy;
        [Tooltip("쉴드 적이 이만큼 살아 있으면 더 내보내지 않고 기다린다")]
        [SerializeField, Min(1)] internal int maxShieldEnemies = 3;
        [Header("Duration이 0일 때")]
        [SerializeField] internal EndlessGrowth endless = new EndlessGrowth();

        /// <summary>끝이 없는 판인지.</summary>
        public bool IsEndless => Duration <= 0f;

        /// <summary>해당 웨이브(1부터)를 끝냈을 때 주는 골드.</summary>
        public int WaveGoldAt(int wave) => waveGold + Mathf.FloorToInt(waveGoldStep * (wave - 1));

        /// <summary>첫 보스 등장 시각. 보스가 없으면 0.</summary>
        public float BossTime => bosses.Length > 0 ? bosses[0].time : 0f;
        /// <summary>첫 보스 프리팹. 보스가 없으면 null.</summary>
        public Enemy BossPrefab => bosses.Length > 0 ? bosses[0].prefab : null;

        [field: Header("전체 난이도: 무기 화력과 플레이어 체력에 맞춰 여기만 바꾼다")]
        [field: SerializeField, Min(0.1f)] public float HealthScale { get; internal set; } = 1f;
        [field: SerializeField, Min(0.1f)] public float DamageScale { get; internal set; } = 1f;

        [SerializeField] internal Phase[] phases = Array.Empty<Phase>();

        // 매 프레임 물어보므로, 자란 구간은 웨이브가 바뀔 때만 새로 만든다.
        private Phase grownFrom;
        private Phase grown;
        private int grownSteps;

        /// <summary>해당 시각에 적용할 구간. 끝이 없는 판이면 마지막 구간 뒤로는 웨이브마다 강해진다.</summary>
        public Phase PhaseAt(float time)
        {
            var phase = ScriptedPhaseAt(time);
            var steps = StepsAt(time);
            if (steps == 0) return phase;
            if (grownFrom != phase || grownSteps != steps)
            {
                grownFrom = phase;
                grownSteps = steps;
                grown = endless.Grow(phase, steps);
            }
            return grown;
        }

        /// <summary>index번째(0부터)로 나올 보스. 끝이 없는 판이면 목록을 되풀이하고, 더 없으면 프리팹이 null이다.</summary>
        public BossSpawn BossAt(int index)
        {
            if (index < bosses.Length) return bosses[index];
            if (!IsEndless || bosses.Length == 0) return default;
            var again = bosses[index % bosses.Length];
            again.time = bosses[^1].time + endless.bossInterval * (index - bosses.Length + 1);
            return again;
        }

        /// <summary>index번째로 나올 보스의 배율. 구간 배율은 곱하지 않고, 목록을 한 바퀴 돌 때마다 강해진다.</summary>
        public EnemyPower BossPowerAt(int index)
        {
            var lap = bosses.Length > 0 ? index / bosses.Length : 0;
            var health = HealthScale * Mathf.Pow(endless.bossHealth, lap);
            return new EnemyPower(health, health, DamageScale * Mathf.Pow(endless.bossDamage, lap),
                Mathf.Pow(endless.bossGold, lap));
        }

        // 배열 순서와 관계없이 가장 늦게 시작한 구간을 고른다.
        private Phase ScriptedPhaseAt(float time)
        {
            Phase result = null;
            foreach (var phase in phases)
                if (phase.startTime <= time && (result == null || phase.startTime >= result.startTime))
                    result = phase;
            return result;
        }

        /// <summary>해당 시각의 구간 번호. 첫 구간이 1.</summary>
        public int WaveAt(float time)
        {
            var wave = 0;
            foreach (var phase in phases)
                if (phase.startTime <= time) wave++;
            return wave + StepsAt(time);
        }

        /// <summary>마지막 구간이 시작된 뒤로 더 지난 웨이브 수. 끝이 있는 판이면 언제나 0.</summary>
        private int StepsAt(float time)
        {
            if (!IsEndless || phases.Length == 0) return 0;
            var lastStart = 0f;
            foreach (var phase in phases) lastStart = Mathf.Max(lastStart, phase.startTime);
            return time < lastStart ? 0 : Mathf.FloorToInt((time - lastStart) / endless.waveLength);
        }
    }
}
