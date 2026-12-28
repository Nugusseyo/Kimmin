namespace JCJ
{
    /// <summary>적이 차지하는 자리. 서로 길을 막는 상대인지 판단한다.</summary>
    public readonly struct Footprint
    {
        // 이보다 큰 적(보스)은 키가 커서 나는 적도 돌아가야 한다.
        private const float GiantRadius = 1.5f;

        public readonly float Radius;
        public readonly bool Airborne;

        public Footprint(float radius, bool airborne = false)
        {
            Radius = radius;
            Airborne = airborne;
        }

        internal bool Blocks(in Footprint other) =>
            Airborne == other.Airborne || Radius > GiantRadius || other.Radius > GiantRadius;
    }
}
