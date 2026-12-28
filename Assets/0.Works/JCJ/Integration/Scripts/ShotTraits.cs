namespace JCJ.Integration
{
    /// <summary>상점에서 파는 능력 가운데 JYG 무기에 대응하는 수치가 없어 명중한 뒤에 따로 처리하는 것들.</summary>
    internal readonly struct ShotTraits
    {
        /// <summary>한 발 쏘고 다음 발까지의 시간(초).</summary>
        internal readonly float Interval;
        internal readonly float BlastRadius;
        internal readonly int Pierce;
        /// <summary>약점에 맞았을 때 더해지는 비율. 0.5면 1.5배.</summary>
        internal readonly float WeakPointBonus;
        internal readonly float PeckDuration;
        internal readonly float PeckInterval;
        internal readonly int PeckChain;

        internal ShotTraits(float interval, float blastRadius, int pierce, float weakPointBonus,
            float peckDuration, float peckInterval, int peckChain)
        {
            Interval = interval;
            BlastRadius = blastRadius;
            Pierce = pierce;
            WeakPointBonus = weakPointBonus;
            PeckDuration = peckDuration;
            PeckInterval = peckInterval;
            PeckChain = peckChain;
        }

        internal float PartScale(WeaponHitReceiver receiver) => receiver.IsWeakPoint ? 1f + WeakPointBonus : 1f;
    }
}
