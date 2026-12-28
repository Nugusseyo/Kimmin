namespace JCJ
{
    /// <summary>피해를 받을 수 있는 모든 것(적, 약점, 방패, 적 투사체, 플레이어).</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(in DamageInfo info);
    }
}
