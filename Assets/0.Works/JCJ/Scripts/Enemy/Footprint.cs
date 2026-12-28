namespace JCJ
{
    /// <summary>적이 차지하는 자리. 서로 길을 막는 상대인지 판단한다.</summary>
    public readonly struct Footprint
    {
        // 이보다 큰 적(보스)은 키가 커서 나는 적도 돌아가야 한다.
        private const float GiantRadius = 1.5f;

        public readonly float Radius;
        public readonly bool Airborne;
        private readonly bool giant;

        public Footprint(float radius, bool airborne = false) : this(radius, airborne, radius > GiantRadius) { }

        private Footprint(float radius, bool airborne, bool giant)
        {
            Radius = radius;
            Airborne = airborne;
            this.giant = giant;
        }

        /// <summary>좌우로 오가는 폭까지 넓힌 자리. 몸이 커진 것은 아니므로 거인으로 보지 않는다.</summary>
        internal Footprint Widen(float width) => new Footprint(Radius + width, Airborne, giant);

        internal bool Blocks(in Footprint other) => Airborne == other.Airborne || giant || other.giant;
    }
}
