using System;
namespace JJM.Shop
{
    public interface IPayment
    {
        int Balance { get; }
        bool TrySpend(int amount);
    }

    public sealed class GoldWallet : IPayment
    {
        public int Balance { get; private set; }
        public GoldWallet(int initial) => Balance = Math.Max(0, initial);
        public void AddGold(int amount)
        {
            if (amount > 0) Balance = (int)Math.Min(int.MaxValue, (long)Balance + amount);
        }
        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Balance) return false;
            Balance -= amount;
            return true;
        }
    }
}
