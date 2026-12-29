namespace Kimmin.UI
{
    /// <summary>눌러서 모았다가 쏘는 무기(벌 스나이퍼). 무기 스크립트에 붙이면 확대 조준경과 차징 표시가 나온다.</summary>
    public interface IChargeWeapon
    {
        /// <summary>모은 정도. 1이면 100%이고, 누르지 않을 때는 0.</summary>
        float ChargeRatio { get; }
        /// <summary>더 모을 수 없는 정도. 1.5면 150%까지 모인다.</summary>
        float MaxChargeRatio { get; }
    }

    /// <summary>탄약 대신 게이지를 쓰는 무기(스컹크). 무기 스크립트에 붙이면 조준점 옆에 막대가 나온다.</summary>
    public interface IGaugeWeapon
    {
        float Gauge { get; }
        float GaugeMax { get; }
        /// <summary>다시 뿌리는 데 필요한 최소량. 막대에 눈금으로 표시한다. 0이면 눈금이 없다.</summary>
        float GaugeMin { get; }
    }
}
