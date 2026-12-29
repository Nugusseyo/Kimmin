namespace JYG.Weapons
{
    /// <summary>쓴 뒤에도 한동안 이어지는 궁극기를 가진 무기. 이어지는 동안 게이지 대신 남은 양을 보여준다.</summary>
    public interface ILastingUltimate
    {
        bool IsUltimateActive { get; }
        /// <summary>남은 양의 비율(0~1).</summary>
        float UltimateRatio { get; }
        /// <summary>남은 양을 적은 글. 예: "3.2초"</summary>
        string UltimateLeft { get; }
    }
}
