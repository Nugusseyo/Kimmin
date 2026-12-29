using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>고양이 연발총. 궁극기를 쓰면 길고양이들이 와서 곁에서 함께 싸운다.</summary>
    public class CatGun : RaycastGun
    {
        [Header("궁극기")]
        [SerializeField] private CatSquadDataSO catSquad;

        private CatSquad _squad;
        private SkillGauge _gauge;

        public override UltimateDataSO Ultimate => catSquad;

        public override void ExecuteUltimate(float power)
        {
            if (_squad == null)
            {
                _gauge = GetComponentInParent<SkillGauge>();
                _squad = CatSquad.Create(catSquad, Aim.transform);
                _squad.Left += Refund;
            }

            _squad.Call(Mathf.RoundToInt(power * catSquad.Spots.Length), GetStat(WeaponStatType.Damage), Perks);

            base.ExecuteUltimate(power);
        }

        // 한 마리만 부르고 돌려받는 것이 이득이 되지 않게, 부른 만큼만 돌려준다.
        private void Refund(float squadRatio)
        {
            if (Perks.Has(UltimatePerk.GaugeRefund)) _gauge.Restore(catSquad.RefundRatio * squadRatio);
        }
    }
}
