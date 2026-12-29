using JYG.Weapons;

namespace Kimmin.UI
{
    /// <summary>
    /// 상점 툴팁에 적는 궁극기 설명. 수치는 궁극기의 데이터에서 읽으므로, 데이터를 고치면 툴팁도 함께 바뀐다.
    /// 궁극기가 움직이는 방식이 바뀌면 여기의 문장도 고친다.
    /// </summary>
    internal static class WeaponTooltipText
    {
        /// <summary>강화하지 않은 궁극기가 게이지를 가득 채워 썼을 때 하는 일.</summary>
        internal static string Summary(UltimateDataSO ultimate) => ultimate switch
        {
            BarrageDataSO d => $"{Number(d.Duration)}초 동안 가까운 적 {d.MaxTargets}명에게 {d.Volleys}번 쏜다",
            CatSquadDataSO d => $"길고양이 {d.Spots.Length}마리가 {Number(d.Duration)}초 동안 함께 싸운다",
            WoodpeckerRushDataSO d => $"딱따구리 {d.FlockSize}마리가 돌격해 쉴드를 부수고 적을 쫀다",
            GroundSpikesDataSO => "탄창을 다 쏠 때까지 바닥에서 가시가 솟는다",
            PoisonZoneDataSO d => $"모든 적을 중독시켜 최대 체력의 {Number(d.HealthPercent)}%를 깎는다",
            RampageDataSO d => $"{Number(d.Duration)}초 동안 가스를 쓰지 않고 더 멀리 뿜는다",
            _ => ""
        };

        /// <summary>강화가 한 단계 쌓일 때마다 궁극기에 더해지는 것.</summary>
        internal static string Stage(UltimateDataSO ultimate) => ultimate switch
        {
            BarrageDataSO d => $"노리는 적 +{d.TargetsPerStage}명",
            CatSquadDataSO d => $"머무는 시간 +{Number(d.DurationPerStage)}초",
            WoodpeckerRushDataSO d => $"딱따구리 +{d.FlockPerStage}마리, 돌격 범위와 피해 증가",
            GroundSpikesDataSO d => $"가시 +{d.RowsPerStage}줄, 피해 증가",
            PoisonZoneDataSO d => $"독 +{Number(d.TimePerStage)}초, 깎는 체력도 증가",
            RampageDataSO => "사거리 증가",
            _ => ""
        };

        /// <summary>강화 항목 하나를 끝까지 올렸을 때 궁극기에 붙는 효과.</summary>
        internal static string Perk(UltimatePerk perk, UltimateDataSO ultimate) => (perk, ultimate) switch
        {
            (UltimatePerk.BigDog, BarrageDataSO d) => $"궁극기에서 가장 가까운 적에게\n대형 강아지를 쏜다. 피해 {Number(d.BigDogDamage)}배",
            (UltimatePerk.ExtraVolleys, BarrageDataSO d) => $"궁극기를 {d.Volleys}번 대신 {d.ExtraVolleys}번 쏜다",
            (UltimatePerk.ShieldErase, _) => "궁극기 마지막 발이 쉴드를 없앤다",
            (UltimatePerk.FastShells, _) => "평소에도 강아지가 더 낮게 날아간다\n궁극기에서는 더 빠르다",

            (UltimatePerk.BigCat, CatSquadDataSO d) => $"궁극기 고양이 한 마리가 커진다\n피해 {Number(d.BigCatDamage)}배",
            (UltimatePerk.QuickCats, _) => "궁극기 고양이가 더 자주 쏜다",
            (UltimatePerk.LongStay, CatSquadDataSO d) => $"궁극기 고양이가 {Number(d.LongStayTime)}초 더 머문다",
            (UltimatePerk.GaugeRefund, CatSquadDataSO d) => $"궁극기가 끝나면 게이지 {Percent(d.RefundRatio)}%를 돌려받는다",

            (UltimatePerk.ChiefBird, WoodpeckerRushDataSO d) => $"궁극기에서 대장이 박치기로 최대 체력을\n{Number(d.ChiefPercent)}% 깎는다. 보스는 {Number(d.ChiefBossPercent)}%",
            (UltimatePerk.BirdStorm, WoodpeckerRushDataSO d) => $"궁극기 딱따구리가 폭풍처럼 날아온다\n피해 {Number(d.StormDamage)}배",
            (UltimatePerk.FastBirds, _) => "궁극기 딱따구리가 더 빠르게 난다",
            (UltimatePerk.ClingingBirds, WoodpeckerRushDataSO d) => $"궁극기 딱따구리가 적 {d.ClingTargets}명에게 남아\n더 쫀다. 보스부터 고른다",

            (UltimatePerk.PiercingCenter, _) => "궁극기 가운데 가시가 커지고\n쉴드를 무시한다",
            (UltimatePerk.SkySpikes, _) => "궁극기 가시 세 줄이 떠 있는 적까지 닿는다",
            (UltimatePerk.QuickSpikes, _) => "궁극기를 훨씬 빠르게 이어서 쏜다",
            (UltimatePerk.WideFan, GroundSpikesDataSO d) => $"궁극기 가시가 {Number(d.WideFanAngle)}도까지 넓게 퍼진다",

            (UltimatePerk.ToxicMist, PoisonZoneDataSO d) => $"궁극기 독이 최대 체력의 {Number(d.ToxicPercent)}%를 더 깎는다\n보스는 덜 깎인다",
            (UltimatePerk.SwiftMist, PoisonZoneDataSO d) => $"궁극기 독이 같은 피해를 {Number(1f / d.SwiftRatio)}배 빨리 준다",
            (UltimatePerk.LastingMist, PoisonZoneDataSO d) => $"궁극기 독이 {Number(d.LastingTime)}초 더 이어진다",
            (UltimatePerk.ToxicSting, PoisonZoneDataSO d) => $"평소에 쏜 침도 최대 체력의 {Number(d.StingPercent)}%를 더 깎는다\n보스는 덜 깎인다",

            (UltimatePerk.Execution, RampageDataSO d) => $"궁극기에 맞은 적은 체력이 {Percent(d.ExecuteRatio)}%\n미만이면 바로 쓰러진다. 보스는 제외",
            (UltimatePerk.WideSpray, _) => "궁극기 가스가 더 넓게 퍼진다",
            (UltimatePerk.LongRampage, RampageDataSO d) => $"궁극기가 {Number(d.LongTime)}초 더 이어진다",
            (UltimatePerk.ShieldMelt, _) => "궁극기 가스가 쉴드와 체력을 함께 깎는다",
            _ => ""
        };

        private static string Number(float value) => value.ToString("0.##");
        private static string Percent(float ratio) => Number(ratio * 100f);
    }
}
