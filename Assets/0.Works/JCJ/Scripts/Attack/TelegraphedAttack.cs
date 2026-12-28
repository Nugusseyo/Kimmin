namespace JCJ
{
    /// <summary>대기 → 예고 → 타격을 반복하는 일반 적 공격.</summary>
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
            if (telegraphing && Context.View && timer <= Context.View.AttackLead) Swing();
            if (timer > 0f) return;

            if (!telegraphing)
            {
                StartTelegraph();
                return;
            }

            SetTelegraph(false);
            timer = Context.Data.AttackInterval;
            Strike();
        }

        public override void Cancel()
        {
            SetTelegraph(false);
            Context = default;
        }

        protected abstract void Strike();

        // 타격 시점은 그대로 두고 애니메이션만 먼저 시작해 맞는 순간을 맞춘다.
        private void Swing()
        {
            if (swung) return;
            swung = true;
            Context.View.PlayAttack();
        }

        private void StartTelegraph()
        {
            swung = false;
            timer = Context.Data.TelegraphTime;
            SetTelegraph(true);
        }

        private void SetTelegraph(bool value)
        {
            telegraphing = value;
            if (Context.View) Context.View.SetTelegraph(value);
        }
    }
}
