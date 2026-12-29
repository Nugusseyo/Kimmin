namespace JJM.Shop
{
    public interface IShop
    {
        int Balance { get; }
        int Level(int index);
        bool CanBuy(int index);
        bool TryBuy(int index);
    }

    public sealed class UpgradeShop : IShop
    {
        readonly IPayment payment;
        readonly UpgradeRule[] rules;
        readonly int[] levels;
        public UpgradeShop(IPayment payment, UpgradeRule[] rules)
        {
            this.payment = payment;
            this.rules = rules;
            levels = new int[rules.Length];
        }
        public int Balance => payment.Balance;
        public int Level(int index) => levels[index];
        public float Value(int index) => rules[index].Value(Level(index));
        public bool CanBuy(int index) =>
            (uint)index < rules.Length && Level(index) < rules[index].maxLevel &&
            Balance >= rules[index].Price(Level(index));
        public bool CanBuyAny
        {
            get
            {
                for (int i = 0; i < rules.Length; i++)
                    if (CanBuy(i)) return true;
                return false;
            }
        }
        public bool TryBuy(int index)
        {
            if (!CanBuy(index) || !payment.TrySpend(rules[index].Price(Level(index)))) return false;
            levels[index]++;
            return true;
        }
    }
}
