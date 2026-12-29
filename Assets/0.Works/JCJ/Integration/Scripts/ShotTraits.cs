namespace JCJ.Integration
{
    /// <summary>상점에서 파는 능력 가운데 JYG 무기에 대응하는 수치가 없어 명중한 뒤에 따로 처리하는 것들.</summary>
    internal readonly struct ShotTraits
    {
        internal readonly float BlastRadius;
        internal readonly int Pierce;
        /// <summary>약점에 맞았을 때 더해지는 비율. 0.5면 1.5배.</summary>
        internal readonly float WeakPointBonus;
        /// <summary>맞은 적의 이동 속도가 줄어드는 비율(0~1).</summary>
        internal readonly float Slow;
        internal readonly float SlowDuration;

        internal ShotTraits(float blastRadius, int pierce, float weakPointBonus, float slow, float slowDuration)
        {
            BlastRadius = blastRadius;
            Pierce = pierce;
            WeakPointBonus = weakPointBonus;
            Slow = slow;
            SlowDuration = slowDuration;
        }

        internal float PartScale(IDamageable part) => part is EnemyWeakPoint ? 1f + WeakPointBonus : 1f;
    }
}
