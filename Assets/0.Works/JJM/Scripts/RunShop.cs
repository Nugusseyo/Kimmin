using System;
using System.Collections.Generic;
using UnityEngine;

namespace JJM.Shop
{
    public sealed class RunShop
    {
        public const int Slots = 4;
        readonly GoldWallet wallet;
        readonly List<ShopItem> pool = new();
        readonly ShopItem[] offers = new ShopItem[Slots];
        readonly bool[] sold = new bool[Slots];
        readonly System.Random rng = new();
        readonly int basePrice, priceStep;
        readonly float[] totals = new float[4];
        readonly int[] levels = new int[4];
        public readonly UpgradeRule[] rules;
        public event Action<RunEffect,float> Applied;
        public event Action Spent;
        public event Action<ShopItem> ItemPurchased;
        public Func<RunEffect,bool> CanUse;
        public int Rerolls { get; private set; }
        public long Price => basePrice + (long)priceStep * Rerolls;
        public bool CanRoll => pool.Count >= Slots && Price <= wallet.Balance;
        public ShopItem Offer(int i) => offers[i];
        public bool Sold(int i) => sold[i];
        public int Level(int i) => levels[i];
        public float Total(RunEffect effect) => totals[(int)effect];
        public static string Label(RunEffect e) => e switch {
            RunEffect.Attack => "전체 공격력", RunEffect.Health => "최대 체력",
            RunEffect.Charge => "스킬 충전량", RunEffect.Defense => "피해 감소",
            RunEffect.Heal => "체력 회복", _ => "스킬 게이지"
        };
        public static string Unit(RunEffect e) => e switch {
            RunEffect.Health or RunEffect.Heal => " HP", RunEffect.Energy => "", _ => "%"
        };

        public RunShop(GoldWallet wallet, ShopItem[] catalog, int basePrice, int priceStep, UpgradeRule[] rules)
        {
            this.wallet = wallet;
            this.basePrice = Mathf.Max(1,basePrice);
            this.priceStep = Mathf.Max(0,priceStep);
            this.rules = rules;
            foreach(var item in catalog)
                if(item && item.available && item.amount > 0 && item.price >= 0 && !pool.Contains(item))
                    pool.Add(item);
            Draw();
        }

        void Draw()
        {
            for(int i=0; i<Slots; i++)
            {
                sold[i] = false;
                if(i >= pool.Count) { offers[i] = null; continue; }
                int j = rng.Next(i,pool.Count);
                (pool[i],pool[j]) = (pool[j],pool[i]);
                offers[i] = pool[i];
            }
        }

        public bool Reroll()
        {
            if (!CanRoll || !wallet.TrySpend((int)Price)) return false;
            Rerolls++;
            Draw();
            Spent?.Invoke();
            return true;
        }

        public bool Usable(RunEffect effect) =>
            (effect != RunEffect.Defense || totals[3] < 80) && (CanUse?.Invoke(effect) ?? true);

        public bool CanBuyItem(int i) =>
            (uint)i < Slots && offers[i] && !sold[i] && offers[i].price <= wallet.Balance && Usable(offers[i].effect);

        public bool CanBuyStat(int i) =>
            (uint)i < rules.Length && levels[i] < rules[i].maxLevel && rules[i].Price(levels[i]) <= wallet.Balance
            && Usable((RunEffect)i);

        public bool CanBuyAny
        {
            get
            {
                for (int i = 0; i < rules.Length; i++)
                    if (CanBuyStat(i)) return true;
                for (int i = 0; i < Slots; i++)
                    if (CanBuyItem(i)) return true;
                return false;
            }
        }

        public bool BuyItem(int i)
        {
            if (!CanBuyItem(i)) return false;
            var item = offers[i];
            wallet.TrySpend(item.price);
            sold[i] = true;
            if (item.IsConsumable)
            {
                ItemPurchased?.Invoke(item);
                Spent?.Invoke();
            }
            else Apply(item.effect, item.amount);
            return true;
        }

        public bool BuyStat(int i)
        {
            if (!CanBuyStat(i)) return false;
            wallet.TrySpend(rules[i].Price(levels[i]));
            levels[i]++;
            Apply((RunEffect)i,rules[i].increment);
            return true;
        }

        void Apply(RunEffect effect, float delta)
        {
            if(effect == RunEffect.Defense) delta = Mathf.Min(delta,80-totals[3]);
            if((int)effect < totals.Length) totals[(int)effect] += delta;
            Applied?.Invoke(effect,delta);
            Spent?.Invoke();
        }
    }
}
