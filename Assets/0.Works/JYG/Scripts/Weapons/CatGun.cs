using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>고양이 연발총. 궁극기를 쓰면 길고양이들이 와서 곁에서 함께 싸운다.</summary>
    public class CatGun : RaycastGun
    {
        [Header("궁극기")]
        [SerializeField] private CatSquadDataSO catSquad;

        private CatSquad _squad;

        public override UltimateDataSO Ultimate => catSquad;

        public override void ExecuteUltimate(float power)
        {
            if (_squad == null) _squad = CatSquad.Create(catSquad, Aim.transform);
            _squad.Call(Mathf.RoundToInt(power * catSquad.Spots.Length), GetStat(WeaponStatType.Damage));

            base.ExecuteUltimate(power);
        }
    }
}
