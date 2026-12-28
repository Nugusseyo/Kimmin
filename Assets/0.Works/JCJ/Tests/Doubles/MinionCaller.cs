namespace JCJ.Tests
{
    /// <summary>자리에 도착하면 바로 졸개 하나를 부르는 보스 공격.</summary>
    public sealed class MinionCaller : EnemyAttack
    {
        public Enemy minionPrefab;

        public override void Begin(in AttackContext context) => context.Summon(minionPrefab, transform.position);
        public override void Tick(float deltaTime) { }
        public override void Cancel() { }
    }
}
