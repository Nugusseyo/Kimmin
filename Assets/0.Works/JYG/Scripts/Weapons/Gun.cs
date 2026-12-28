using UnityEngine;

namespace JYG.Weapons
{
    public class Gun : Weapon
    {
        [SerializeField] private Transform firePoint;

        private WeaponAim _aim;

        private void Awake()
        {
            _aim = GetComponentInParent<WeaponAim>();
        }

        public override void Execute()
        {
            // base.Execute()가 탄약을 줄이므로, 발사 가능 여부는 그 전에 확인한다.
            bool canExecute = CanExecute;
            base.Execute();
            if (canExecute) Shoot(_aim.Target);
        }

        /// <summary>투사체를 발사한다. 대상이 있으면 투사체가 따라간다. 발사 시점이나 연출이 다른 총은 override한다.</summary>
        protected virtual void Shoot(AimTarget target)
        {
            Vector3 origin = firePoint.position;
            Vector3 toAim = (target.IsValid ? target.Position : _aim.AimPoint) - origin;
            Quaternion aimRotation = target.IsValid ? Quaternion.LookRotation(toAim) : firePoint.rotation;
            float distance = toAim.magnitude;

            int count = ProjectileCount;
            for (int i = 0; i < count; i++)
            {
                // 대상을 잡았으면 첫 발은 정확히 맞히고, 나머지는 대상 둘레로 퍼뜨린다.
                bool isExact = target.IsValid && i == 0;
                Quaternion rotation = isExact ? aimRotation : aimRotation * GetSpreadRotation();
                AimTarget projectileTarget = target.IsValid ? target.MovedTo(origin + rotation * Vector3.forward * distance) : target;

                Projectile projectile = Instantiate(Data.ProjectilePrefab, origin, rotation);
                projectile.Init(Damage, ProjectileSpeed, projectileTarget, distance, RaiseHit);
            }
        }

        /// <summary>조준 방향 1m 앞에 SpreadAngle 크기의 원을 두고, 그 안의 랜덤 좌표를 향하는 회전을 구한다.</summary>
        private Quaternion GetSpreadRotation()
        {
            float radius = Mathf.Tan(SpreadAngle * Mathf.Deg2Rad);
            Vector2 offset = Random.insideUnitCircle * radius;

            return Quaternion.LookRotation(new Vector3(offset.x, offset.y, 1f));
        }
    }
}
