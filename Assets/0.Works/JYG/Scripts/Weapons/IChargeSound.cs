using JCJ;

namespace JYG.Weapons
{
    /// <summary>힘을 모으는 동안 소리가 나는 무기. 쏘거나 그만두면 소리도 끊긴다.</summary>
    public interface IChargeSound
    {
        bool IsCharging { get; }
        SoundCue ChargeSound { get; }
    }
}
