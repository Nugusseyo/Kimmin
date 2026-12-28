using UnityEngine;

namespace JYG.Weapons
{
    public class Gun : Weapon
    {
        [SerializeField] private Transform firePoint;

        public override void Execute()
        {
            // base.Execute()가 탄약을 줄이므로, 발사 가능 여부는 그 전에 확인한다.
            bool canExecute = CanExecute;
            base.Execute();
            if (!canExecute) return;

            int count = ProjectileCount;
            for (int i = 0; i < count; i++)
            {
                Projectile projectile = Instantiate(Data.ProjectilePrefab, firePoint.position, GetSpreadRotation());
                projectile.Init(Damage, ProjectileSpeed);
            }
        }

        /// <summary>조준 방향 1m 앞에 SpreadAngle 크기의 원을 두고, 그 안의 랜덤 좌표를 향하는 회전을 구한다.</summary>
        private Quaternion GetSpreadRotation()
        {
            float radius = Mathf.Tan(SpreadAngle * Mathf.Deg2Rad);
            Vector2 offset = Random.insideUnitCircle * radius;

            return firePoint.rotation * Quaternion.LookRotation(new Vector3(offset.x, offset.y, 1f));
        }
    }
}
