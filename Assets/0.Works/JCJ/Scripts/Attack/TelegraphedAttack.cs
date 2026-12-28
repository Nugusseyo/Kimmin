namespace JCJ
{
    /// <summary>예고 → 타격 → 대기를 반복하는 일반 적 공격.</summary>
    public abstract class TelegraphedAttack : EnemyAttack
    {
        private float timer;
        private bool telegraphing;
        private bool swung;

        protected AttackContext Context { get; private set; }

        public override void Begin(in AttackContext context)
        {
            Context = context;
            StartTelegraph();
        }

        public override void Tick(float deltaTime)
        {
            timer -= deltaTime;
            if (telegraphing) SwingInTime();
            if (timer > 0f) return;

            if (!telegraphing)
            {
                StartTelegraph();
                return;
            }

            EndTelegraph();
            timer = Context.Data.AttackInterval;
            Strike();
        }

        public override void Cancel()
        {
            EndTelegraph();
            Context = default;
        }

        protected abstract void Strike();

        // 타격 시점은 그대로 두고 애니메이션만 먼저 시작해 맞는 순간을 맞춘다.
        private void SwingInTime()
        {
            if (swung || !Context.View || timer > Context.View.AttackLead) return;
            swung = true;
            Context.View.PlayAttack();
        }

        private void StartTelegraph()
        {
            telegraphing = true;
            swung = false;
            timer = Context.Data.TelegraphTime;
            if (Context.View) Context.View.BeginTelegraph(timer);
        }

        private void EndTelegraph()
        {
            if (!telegraphing) return;
            telegraphing = false;
            if (Context.View) Context.View.EndTelegraph();
        }
    }
}
