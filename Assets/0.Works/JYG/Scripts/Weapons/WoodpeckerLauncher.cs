using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>적에게 붙어 쪼는 딱따구리를 날려 보내는 런처. 궁극기를 쓰면 딱따구리 떼가 돌격한다.</summary>
    public class WoodpeckerLauncher : Launcher
    {
        [Header("궁극기")]
        [SerializeField] private WoodpeckerRushDataSO rush;

        public override UltimateDataSO Ultimate => rush;

        public override void ExecuteUltimate(float power)
        {
            new WoodpeckerRush(rush, power, MuzzlePosition, transform.forward).Launch();
            base.ExecuteUltimate(power);
        }

        protected override void ShootOne(Vector3 origin, Quaternion rotation, AimTarget target, float distance)
        {
            var woodpecker = (Woodpecker)Instantiate(Data.ProjectilePrefab, origin, rotation);
            woodpecker.SetPecks(PeckCount, PeckRate);
            woodpecker.Init(Damage, ProjectileSpeed, target, distance, RaiseHit);
        }
    }
}
