using JCJ;
using Kimmin.UI;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 누르고 있는 동안 힘을 모으고, 떼는 순간 모은 만큼 세게 쏘는 총. 맞은 적에게는 독이 하나씩 쌓인다.
    /// 무기 데이터의 IsAutomatic을 켜야 누르고 있는 동안 힘이 모인다. 궁극기를 쓰면 맵 전체에 독 안개가 깔린다.
    /// </summary>
    public class SniperGun : RaycastGun, IChargeWeapon
    {
        [SerializeField] private PoisonEffect poisonPrefab;
        [Tooltip("모은 만큼 커지는 총구의 독 방울. 크기가 1일 때가 다 모은 크기다")]
        [SerializeField] private Transform chargeDrop;

        [Header("궁극기")]
        [SerializeField] private PoisonZoneDataSO poisonZone;

        private float _chargeStartTime;
        private float _shotPower;

        public override UltimateDataSO Ultimate => poisonZone;
        public override float HitDamage => Damage * _shotPower;
        public bool IsCharging { get; private set; }
        /// <summary>모은 정도. 0이면 막 누른 상태, 1이면 다 모은 상태.</summary>
        public float ChargeRatio
        {
            get
            {
                if (!IsCharging) return 0f;
                return ChargeTime > 0f ? Mathf.Clamp01((Time.time - _chargeStartTime) / ChargeTime) : 1f;
            }
        }
        /// <summary>지금 떼면 나갈 위력. 1이면 100%.</summary>
        public float ChargePower => Mathf.Lerp(MinChargePower, MaxChargePower, ChargeRatio);

        /// <summary>힘을 모으기 시작한다. 총알은 뗄 때 쓴다.</summary>
        public override void Execute()
        {
            if (IsCharging) return;

            if (CanExecute)
            {
                IsCharging = true;
                _chargeStartTime = Time.time;
            }
            else if (!IsCoolingDown)
            {
                Reload();
            }
        }

        public override void Release()
        {
            if (!IsCharging) return;

            _shotPower = ChargePower;
            IsCharging = false;
            base.Execute();
        }

        public override void CancelAttack()
        {
            IsCharging = false;
        }

        public override void ExecuteUltimate(float power)
        {
            Instantiate(poisonZone.ZonePrefab).Init(poisonZone, power, MuzzlePosition);
            base.ExecuteUltimate(power);
        }

        /// <summary>방금 쏜 침의 독을 적에게 하나 쌓는다. 침이 뚫고 지나간 적에게는 밖에서 부른다.</summary>
        public void Poison(Enemy enemy)
        {
            if (enemy.IsAlive) PoisonEffect.Apply(poisonPrefab, enemy, PoisonDamage * _shotPower, PoisonDuration);
        }

        protected override void HitTarget(IDamageable target, RaycastHit hit, Vector3 direction)
        {
            target.TakeDamage(new DamageInfo(HitDamage, hit.point, direction));

            var enemy = hit.collider.GetComponentInParent<Enemy>();
            if (enemy != null) Poison(enemy);

            RaiseHit();
        }

        private void Update()
        {
            chargeDrop.localScale = Vector3.one * ChargeRatio;
        }

        // 모으다가 다른 무기로 바꾸면 쏘지 않고 그만둔다.
        private void OnDisable()
        {
            CancelAttack();
        }
    }
}
