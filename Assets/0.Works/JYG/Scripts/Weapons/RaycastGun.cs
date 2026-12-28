using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>투사체 대신 레이를 쏘는 총. 쏘는 순간 가장 먼저 닿은 대상 하나에게 피해를 주고, 관통하지 않는다.</summary>
    [RequireComponent(typeof(WeaponAnimator))]
    public class RaycastGun : Gun
    {
        // 레이는 콜라이더 안에서 시작하면 맞지 않는다. 총구에 닿을 만큼 붙은 적도 맞도록 조금 뒤에서 시작한다.
        private const float StartOffset = 0.4f;

        [SerializeField, Min(0f)] private float range = 60f;
        [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
        [Tooltip("쏜 자리에 잠깐 보이는 궤적")]
        [SerializeField] private Tracer tracerPrefab;

        private WeaponAnimator _animator;

        protected override void Awake()
        {
            base.Awake();
            _animator = GetComponent<WeaponAnimator>();
        }

        protected override void Shoot(AimTarget target)
        {
            _animator.PlayFire();
            // 적은 Update에서 움직이므로, 콜라이더를 현재 위치로 맞춘 뒤 검사한다.
            Physics.SyncTransforms();
            base.Shoot(target);
        }

        protected override void ShootOne(Vector3 origin, Quaternion rotation, AimTarget target, float distance)
        {
            Vector3 direction = rotation * Vector3.forward;
            Vector3 end = origin + direction * range;

            if (Physics.Raycast(origin - direction * StartOffset, direction, out RaycastHit hit, range + StartOffset, hitLayers, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;

                var damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null && damageable.IsAlive)
                {
                    damageable.TakeDamage(new DamageInfo(Damage, hit.point, direction));
                    RaiseHit();
                }
            }

            Tracer tracer = Instantiate(tracerPrefab);
            tracer.Init(origin, end);
        }
    }
}
