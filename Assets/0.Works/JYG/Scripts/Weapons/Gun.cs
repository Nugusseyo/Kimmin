using UnityEngine;

namespace JYG.Weapons
{
    [RequireComponent(typeof(WeaponAnimator))]
    public class Gun : Weapon
    {
        [SerializeField] private Transform firePoint;

        private WeaponAim _aim;
        private WeaponAnimator _animator;

        protected WeaponAim Aim => _aim;
        protected Vector3 MuzzlePosition => firePoint.position;
        protected float FireAnimationSpeed => _animator.FireSpeed;

        private void Awake()
        {
            _aim = GetComponentInParent<WeaponAim>();
            _animator = GetComponent<WeaponAnimator>();
        }

        public override void Execute()
        {
            // base.Execute()가 탄약을 줄이므로, 발사 가능 여부는 그 전에 확인한다.
            bool canExecute = CanExecute;
            base.Execute();
            if (!canExecute) return;

            PlayFire();
            Shoot(_aim.Target);
        }

        protected void PlayFire() => _animator.PlayFire();

        /// <summary>발사한다. 한 번에 여러 발이면 퍼뜨린다. 발사 시점이나 연출이 다른 총은 override한다.</summary>
        protected virtual void Shoot(AimTarget target)
        {
            Vector3 origin = MuzzlePosition;
            Vector3 toAim = GetMuzzleToAim(target);
            Quaternion aimRotation = Quaternion.LookRotation(toAim);
            float distance = toAim.magnitude;

            int count = ProjectileCount;
            for (int i = 0; i < count; i++)
            {
                // 대상을 잡았으면 첫 발은 정확히 맞히고, 나머지는 대상 둘레로 퍼뜨린다.
                bool isExact = target.IsValid && i == 0;
                Quaternion rotation = isExact ? aimRotation : aimRotation * GetSpreadRotation();
                AimTarget shotTarget = target.IsValid ? target.MovedTo(origin + rotation * Vector3.forward * distance) : target;

                ShootOne(origin, rotation, shotTarget, distance);
            }

            RaiseFired();
        }

        /// <summary>총구에서 조준한 곳까지의 방향과 거리. 반동으로 총이 흔들리는 중에도 조준한 곳으로 나가도록, 총구 방향 대신 이것을 쓴다.</summary>
        protected Vector3 GetMuzzleToAim(AimTarget target) => GetAimPosition(target) - MuzzlePosition;

        /// <summary>조준한 곳. 대상을 잡았으면 그 대상의 위치다.</summary>
        protected Vector3 GetAimPosition(AimTarget target) => target.IsValid ? target.Position : _aim.AimPoint;

        /// <summary>한 발을 내보낸다. 기본은 투사체이고, 대상이 있으면 따라간다. 투사체가 아닌 것을 쏘는 총은 override한다.</summary>
        /// <param name="distance">조준한 지점까지의 거리</param>
        protected virtual void ShootOne(Vector3 origin, Quaternion rotation, AimTarget target, float distance)
        {
            Projectile projectile = Instantiate(Data.ProjectilePrefab, origin, rotation);
            projectile.Init(Damage, ProjectileSpeed, target, distance, RaiseHit);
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
