namespace JYG.Weapons
{
    /// <summary>투사체에 맞아 데미지를 받을 수 있는 대상.</summary>
    public interface IDamageable
    {
        void TakeDamage(float damage);
    }
}
