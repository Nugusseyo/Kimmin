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
            [Min(0.1f)] public float spawnInterval = 2f;
            [Min(0.1f)] public float healthMultiplier = 1f;
            [Min(0.1f)] public float damageMultiplier = 1f;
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

        [field: SerializeField, Min(1)] public float Duration { get; internal set; } = 300f;
        [field: SerializeField, Min(0)] public float BossTime { get; internal set; } = 240f;
        [field: SerializeField] public Enemy BossPrefab { get; internal set; }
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
    }
}
