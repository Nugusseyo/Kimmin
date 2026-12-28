namespace JCJ
{
    public sealed class MeleeAttack : TelegraphedAttack
    {
        protected override void Strike()
        {
            var direction = Context.TargetPoint.position - transform.position;
            Context.Target.TakeDamage(new DamageInfo(Context.Damage, Context.TargetPoint.position, direction.normalized));
        }
    }
}
