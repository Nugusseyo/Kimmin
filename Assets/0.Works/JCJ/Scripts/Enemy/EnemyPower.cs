using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>정예 적에게 더 곱하는 배율.</summary>
    [Serializable]
    public struct EliteStats
    {
        [Min(1)] public float health;
        [Min(1)] public float damage;
        [Min(1)] public float gold;
        [Min(1)] public float scale;
    }

    /// <summary>적 하나에 곱하는 배율. 구간 난이도와 정예 보정을 합친 값이다.</summary>
    public readonly struct EnemyPower
    {
        public static readonly EnemyPower Normal = new EnemyPower(1f);

        public readonly float Health;
        public readonly float Shield;
        public readonly float Damage;
        public readonly float Gold;
        public readonly float Scale;
        public readonly bool IsElite;

        /// <summary>쉴드에는 체력과 같은 배율을 곱한다.</summary>
        public EnemyPower(float health, float damage = 1f) : this(health, health, damage, 1f) { }

        public EnemyPower(float health, float shield, float damage, float gold)
            : this(health, shield, damage, gold, 1f, false) { }

        private EnemyPower(float health, float shield, float damage, float gold, float scale, bool isElite)
        {
            Health = health;
            Shield = shield;
            Damage = damage;
            Gold = gold;
            Scale = scale;
            IsElite = isElite;
        }

        /// <summary>같은 구간에 나오는 정예의 배율.</summary>
        public EnemyPower AsElite(in EliteStats elite) =>
            new EnemyPower(Health * elite.health, Shield * elite.health, Damage * elite.damage, Gold * elite.gold,
                Scale * elite.scale, true);
    }
}
