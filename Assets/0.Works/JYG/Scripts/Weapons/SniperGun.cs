using JCJ;
using Kimmin.UI;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 누르고 있는 동안 힘을 모으고, 떼는 순간 모은 만큼 세게 쏘는 총. 맞은 적에게는 독이 하나씩 쌓인다.
    /// 침과 독은 모두 쉴드를 무시하고 체력을 바로 깎는다. 화면에서 가리키는 대로 맞아서, 앞의 적 너머로 보이는 적도 맞힌다.
    /// 무기 데이터의 IsAutomatic을 켜야 누르고 있는 동안 힘이 모인다. 궁극기를 쓰면 맵 전체에 독 안개가 깔린다.
    /// </summary>
    public class SniperGun : RaycastGun, IChargeWeapon, IChargeSound
    {
        // 대상이 딛고 선 바닥이나 바로 뒤의 벽을 가로막은 것으로 보지 않는다.
        private const float WallMargin = 0.1f;

        [SerializeField] private PoisonEffect poisonPrefab;
        [Tooltip("모은 만큼 커지는 총구의 독 방울. 크기가 1일 때가 100% 모은 크기다")]
        [SerializeField] private Transform chargeDrop;
        [Tooltip("모으기 시작할 때 한 번 나는 소리. 쏘거나 그만두면 서서히 끊긴다")]
        [SerializeField] private SoundCue chargeSound = new();

        [Header("궁극기")]
        [SerializeField] private PoisonZoneDataSO poisonZone;

        private readonly RaycastHit[] _hits = new RaycastHit[32];
        private float _chargedTime;
        private float _shotPower;

        public override UltimateDataSO Ultimate => poisonZone;
        public override float HitDamage => Damage * _shotPower;
        public override ShieldRule ShieldRule => ShieldRule.Ignore;
        public bool IsCharging { get; private set; }
        public SoundCue ChargeSound => chargeSound;
        /// <summary>모은 정도. 0이면 막 누른 상태, 1이면 100%. 그 뒤로도 같은 빠르기로 MaxChargeRatio까지 모인다.</summary>
        public float ChargeRatio
        {
            get
            {
                if (!IsCharging) return 0f;
                return ChargeTime > 0f ? Mathf.Min(MaxChargeRatio, _chargedTime / ChargeTime) : MaxChargeRatio;
            }
        }
        /// <summary>지금 떼면 나갈 위력. 1이면 무기의 피해 그대로다. 100%를 넘겨 모으면 넘긴 비율만큼 더 세진다.</summary>
        public float ChargePower => Mathf.Lerp(MinChargePower, MaxChargePower, ChargeRatio) * Mathf.Max(1f, ChargeRatio);

        /// <summary>힘을 모으기 시작한다. 총알은 뗄 때 쓴다.</summary>
        public override void Execute()
        {
            if (IsCharging) return;

            if (CanExecute)
            {
                IsCharging = true;
                _chargedTime = 0f;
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
            Instantiate(poisonZone.ZonePrefab).Init(poisonZone, Perks, power, MuzzlePosition);
            base.ExecuteUltimate(power);
        }

        /// <summary>방금 쏜 침의 독을 적에게 하나 쌓는다. 침이 뚫고 지나간 적에게는 밖에서 부른다.</summary>
        public void Poison(Enemy enemy)
        {
            if (!enemy.IsAlive) return;

            // 덜 모아 쏘면 비율 피해도 그만큼 줄지만, 다 모았다고 정해진 비율을 넘지는 않는다.
            float percentDamage = enemy.Health.Max * poisonZone.GetStingPercent(Perks, enemy.Data.IsBoss) * 0.01f * Mathf.Min(1f, _shotPower);
            PoisonEffect.Apply(poisonPrefab, enemy, PoisonDamage * _shotPower + percentDamage / PoisonDuration, PoisonDuration, ShieldRule);
        }

        // 총은 카메라보다 낮아서, 화면에서는 대상을 가리지 않는 앞의 적이 총알이 지나가는 길에는 걸린다.
        // 화면에서 보이는 대상은 그런 적을 지나쳐 보이는 그 지점에 맞힌다. 벽은 지나치지 않는다.
        protected override bool TryFindHit(Ray ray, float distance, LayerMask layers, out RaycastHit hit)
        {
            if (!Aim.TryGetSight(out RaycastHit sight) || IsWallBetween(ray, sight.point, layers))
                return base.TryFindHit(ray, distance, layers, out hit);

            hit = sight;
            return true;
        }

        private bool IsWallBetween(Ray ray, Vector3 point, LayerMask layers)
        {
            float distance = Vector3.Distance(ray.origin, point) - WallMargin;
            int count = Physics.RaycastNonAlloc(ray, _hits, distance, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (_hits[i].collider.GetComponentInParent<IDamageable>() == null) return true;

            return false;
        }

        protected override void HitTarget(IDamageable target, RaycastHit hit, Vector3 direction)
        {
            target.TakeDamage(new DamageInfo(HitDamage, hit.point, direction, shield: ShieldRule));

            var enemy = hit.collider.GetComponentInParent<Enemy>();
            if (enemy != null) Poison(enemy);

            RaiseHit();
        }

        private void Update()
        {
            // 조준하는 동안 시간이 느려져도 힘은 제 빠르기로 모인다. 게임을 멈춘 동안에는 모이지 않는다.
            if (IsCharging && Time.timeScale > 0f) _chargedTime += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
            chargeDrop.localScale = Vector3.one * ChargeRatio;
        }

        // 모으다가 다른 무기로 바꾸면 쏘지 않고 그만둔다.
        private void OnDisable()
        {
            CancelAttack();
        }
    }
}
