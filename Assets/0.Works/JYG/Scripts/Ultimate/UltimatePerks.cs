using System.Collections.Generic;

namespace JYG.Weapons
{
    /// <summary>상점의 강화 항목 하나를 끝까지 올렸을 때 그 무기의 궁극기에 붙는 효과.</summary>
    public enum UltimatePerk
    {
        // 강아지
        BigDog,
        ExtraVolleys,
        ShieldErase,
        FastShells,

        // 고양이
        BigCat,
        QuickCats,
        LongStay,
        GaugeRefund,

        // 딱따구리
        ChiefBird,
        BirdStorm,
        FastBirds,
        ClingingBirds,

        // 고슴도치
        PiercingCenter,
        SkySpikes,
        QuickSpikes,
        WideFan,

        // 벌
        ToxicMist,
        SwiftMist,
        LastingMist,
        ToxicSting,

        // 스컹크
        Execution,
        WideSpray,
        LongRampage,
        ShieldMelt
    }

    /// <summary>무기를 강화한 만큼 궁극기가 세지는 정도. 상점이 없는 씬에서는 아무것도 붙지 않는다.</summary>
    public class UltimatePerks
    {
        private readonly HashSet<UltimatePerk> _perks = new();

        /// <summary>강화를 몇 묶음 했는지. 한 묶음마다 궁극기가 한 단계씩 세진다.</summary>
        public int Stage { get; private set; }

        public bool Has(UltimatePerk perk) => _perks.Contains(perk);

        public void Set(int stage, IEnumerable<UltimatePerk> perks)
        {
            Stage = stage;
            _perks.Clear();
            _perks.UnionWith(perks);
        }
    }
}
