using JYG.Weapons;

namespace JJM.Shop
{
    public sealed class RunEffects
    {
        readonly WeaponController weapons;
        readonly PlayerHealth hp;
        readonly SkillGauge gauge;

        public RunEffects(WeaponController controller)
        {
            weapons = controller;
            hp = controller.GetComponent<PlayerHealth>();
            gauge = controller.GetComponent<SkillGauge>();
        }

        public bool CanUse(RunEffect effect) => effect switch {
            RunEffect.Heal => hp && hp.IsAlive && hp.Current < hp.Max,
            RunEffect.Health or RunEffect.Defense => hp && hp.IsAlive,
            RunEffect.Energy => gauge && gauge.Ratio < 1,
            _ => weapons.Weapons.Count > 0
        };

        public void Apply(RunEffect effect,float amount)
        {
            switch(effect)
            {
                case RunEffect.Health: hp.IncreaseMax(amount); break;
                case RunEffect.Heal: hp.Heal(amount); break;
                case RunEffect.Defense: hp.AddDefense(amount); break;
                case RunEffect.Energy: gauge.Add(amount); break;
                case RunEffect.Attack:
                case RunEffect.Charge:
                    var stat = effect == RunEffect.Attack ? WeaponStatType.Damage : WeaponStatType.GaugePerHit;
                    foreach(var weapon in weapons.Weapons) weapon.AddMultiplier(stat, amount / 100f);
                    break;
            }
        }
    }
}
