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
            [Min(0.1f)] public float damageMultiplier = 1f;
            [Tooltip("일반 적이 정예로 나올 확률")]
            [Range(0, 1)] public float eliteChance;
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

        [Serializable]
        public struct BossSpawn
        {
            [Min(0)] public float time;
            public Enemy prefab;
        }

        [field: SerializeField, Min(1)] public float Duration { get; internal set; } = 300f;
        [field: SerializeField, Min(0)] public float RestTime { get; internal set; } = 6f;
        [field: SerializeField, Min(0)] public float WaveRestTime { get; internal set; } = 5f;
        [SerializeField] internal BossSpawn[] bosses = Array.Empty<BossSpawn>();

        /// <summary>첫 보스 등장 시각. 보스가 없으면 0.</summary>
        public float BossTime => bosses.Length > 0 ? bosses[0].time : 0f;
        /// <summary>첫 보스 프리팹. 보스가 없으면 null.</summary>
        public Enemy BossPrefab => bosses.Length > 0 ? bosses[0].prefab : null;

        [field: Header("전체 난이도: 무기 화력과 플레이어 체력에 맞춰 여기만 바꾼다")]
        [field: SerializeField, Min(0.1f)] public float HealthScale { get; internal set; } = 1f;
        [field: SerializeField, Min(0.1f)] public float DamageScale { get; internal set; } = 1f;

        [SerializeField] internal Phase[] phases = Array.Empty<Phase>();

        /// <summary>해당 시각에 적용할 구간. 배열 순서와 관계없이 가장 늦게 시작한 구간을 고른다.</summary>
        public Phase PhaseAt(float time)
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
            return wave;
        }
    }
}
