using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>적에게 붙어 쪼는 딱따구리를 날려 보내는 런처.</summary>
    public class WoodpeckerLauncher : Launcher
    {
        protected override void ShootOne(Vector3 origin, Quaternion rotation, AimTarget target, float distance)
        {
            var woodpecker = (Woodpecker)Instantiate(Data.ProjectilePrefab, origin, rotation);
            woodpecker.SetPecks(PeckCount, PeckRate);
            woodpecker.Init(Damage, ProjectileSpeed, target, distance, RaiseHit);
        }
    }
}
