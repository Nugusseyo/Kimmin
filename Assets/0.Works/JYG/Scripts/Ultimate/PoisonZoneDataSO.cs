using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>벌의 궁극기. 맵 전체에 독 안개를 깔아 모든 적을 중독시킨다.</summary>
    [CreateAssetMenu(fileName = "PoisonZone", menuName = "JYG/Ultimate/Poison Zone")]
    public class PoisonZoneDataSO : UltimateDataSO
    {
        [field: Header("독 영역")]
        [field: SerializeField] public PoisonZone ZonePrefab { get; private set; }
        [field: Tooltip("독 안개가 깔려 있는 시간(초)")]
        [field: SerializeField, Min(0f)] public float ZoneDuration { get; private set; } = 2f;
        [field: Tooltip("독이 이어지는 시간(초). 적마다 중독된 순간부터 센다")]
        [field: SerializeField, Min(0.1f)] public float PoisonDuration { get; private set; } = 10f;
        [field: Tooltip("게이지를 가득 채워 썼을 때, 독이 끝날 때까지 깎는 체력의 합. 최대 체력에 대한 비율(%)")]
        [field: SerializeField, Range(0f, 100f)] public float HealthPercent { get; private set; } = 15f;
        [field: Tooltip("비율로 구한 피해의 합이 이보다 작으면 이만큼 깎는다. 체력이 적은 적에게 쓰이고, 웨이브의 체력 배율만큼 함께 커진다")]
        [field: SerializeField, Min(0f)] public float MinDamage { get; private set; } = 60f;

        [field: Header("강화")]
        [field: Tooltip("강화 한 단계마다 늘어나는 비율 피해(%)")]
        [field: SerializeField, Min(0f)] public float PercentPerStage { get; private set; } = 1f;
        [field: Tooltip("강화 한 단계마다 독이 더 이어지는 시간(초). 1초에 받는 피해는 그대로라서 피해의 합도 늘어난다")]
        [field: SerializeField, Min(0f)] public float TimePerStage { get; private set; } = 1f;
        [field: Tooltip("침 피해를 끝까지 올렸을 때 늘어나는 비율 피해(%)")]
        [field: SerializeField, Min(0f)] public float ToxicPercent { get; private set; } = 5f;
        [field: Tooltip("충전 시간을 끝까지 올렸을 때 독이 더 이어지는 시간(초)")]
        [field: SerializeField, Min(0f)] public float LastingTime { get; private set; } = 1f;
        [field: Tooltip("추가 관통을 끝까지 올렸을 때 독이 이어지는 시간에 곱하는 배율. 피해의 합은 그대로다")]
        [field: SerializeField, Range(0.1f, 1f)] public float SwiftRatio { get; private set; } = 0.5f;
        [field: Tooltip("약점 피해율을 끝까지 올렸을 때, 평소에 쏜 침의 독이 더 깎는 체력. 최대 체력에 대한 비율(%)")]
        [field: SerializeField, Min(0f)] public float StingPercent { get; private set; } = 5f;
        [field: Tooltip("강화로 늘어난 비율 피해 가운데 보스가 받는 비율")]
        [field: SerializeField, Range(0f, 1f)] public float BossBonusRatio { get; private set; } = 0.33f;

        /// <summary>강화까지 더해, 독이 끝날 때까지 깎는 체력의 비율(%).</summary>
        public float GetPercent(UltimatePerks perks, bool isBoss)
        {
            float percent = HealthPercent + PercentPerStage * perks.Stage + (perks.Has(UltimatePerk.ToxicMist) ? ToxicPercent : 0f);
            float bonus = percent * GetStretch(perks) - HealthPercent;
            return HealthPercent + bonus * (isBoss ? BossBonusRatio : 1f);
        }

        /// <summary>강화해서 독이 길어진 배율. 길어진 만큼 피해의 합도 늘어난다.</summary>
        public float GetStretch(UltimatePerks perks) =>
            1f + (TimePerStage * perks.Stage + (perks.Has(UltimatePerk.LastingMist) ? LastingTime : 0f)) / PoisonDuration;

        /// <summary>강화까지 더해 독이 이어지는 시간(초).</summary>
        public float GetDuration(UltimatePerks perks) =>
            PoisonDuration * GetStretch(perks) * (perks.Has(UltimatePerk.SwiftMist) ? SwiftRatio : 1f);

        /// <summary>평소에 쏜 침의 독이 더 깎는 체력의 비율(%).</summary>
        public float GetStingPercent(UltimatePerks perks, bool isBoss) =>
            perks.Has(UltimatePerk.ToxicSting) ? StingPercent * (isBoss ? BossBonusRatio : 1f) : 0f;
    }
}
