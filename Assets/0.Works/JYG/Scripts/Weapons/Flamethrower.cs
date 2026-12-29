using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using Kimmin.UI;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 누르고 있는 동안 총알을 쓰며 앞으로 불을 뿜는 총. 발사 간격마다 불길 안의 모든 적에게 피해를 준다.
    /// 불길은 SprayRange만큼 뻗고 SpreadAngle만큼 퍼진다. PoisonDamage가 있으면 닿은 적이 불길에서 벗어난 뒤에도 독이 남는다.
    /// 궁극기를 쓰면 폭주해서, 정해진 시간 동안 총알을 쓰지 않고 더 멀리 더 빠르게 뿜는다.
    /// 적이 쏜 탄환에는 피해를 BulletDamageRate배로 준다. 화학 공격이라 쉴드에 막혀 피해가 줄어들지 않는다.
    /// </summary>
    public class Flamethrower : Gun, IGaugeWeapon, ILastingUltimate
    {
        // 다음 발이 한두 프레임 늦어도 불길이 끊겨 보이지 않게 한다.
        private const float FlameGraceTime = 0.05f;

        [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
        [Tooltip("불길. 뻗는 거리와 퍼지는 각도는 스탯에 맞춰진다")]
        [SerializeField] private ParticleSystem flame;
        [SerializeField] private PoisonEffect poisonPrefab;

        [Header("궁극기")]
        [SerializeField] private RampageDataSO rampage;

        private readonly Collider[] _colliders = new Collider[128];
        private readonly RaycastHit[] _hits = new RaycastHit[32];
        private readonly HashSet<IDamageable> _burned = new();
        private float _flameEndTime;
        private float _rampageEndTime;
        private float _rampageDuration;

        public override UltimateDataSO Ultimate => rampage;
        public override bool CanUseUltimate => !IsRampaging;
        public override bool IsAmmoFree => IsRampaging;
        public override ShieldRule ShieldRule => IsRampagingWith(UltimatePerk.ShieldMelt) ? ShieldRule.Both : ShieldRule.Corrode;
        public override float SprayRange =>
            IsRampaging ? base.SprayRange * (rampage.RangeMultiplier + rampage.RangePerStage * Perks.Stage) : base.SprayRange;
        public override float SpreadAngle =>
            IsRampagingWith(UltimatePerk.WideSpray) ? base.SpreadAngle * rampage.WideSpread : base.SpreadAngle;
        public override float FireInterval => IsRampaging ? base.FireInterval / rampage.FireRateMultiplier : base.FireInterval;
        // 폭주로 맞힌 것까지 게이지를 채우면, 폭주가 끝나자마자 다른 궁극기를 또 쓸 수 있다.
        public override float GaugePerHit => IsRampaging ? 0f : base.GaugePerHit;

        // 총알을 한 발씩 세지 않고 남은 양을 막대로 보여준다.
        public float Gauge => CurrentAmmo;
        public float GaugeMax => MagazineSize;
        public float GaugeMin => 0f;

        public bool IsRampaging { get; private set; }
        /// <summary>폭주가 끝날 때까지 남은 시간(초).</summary>
        public float RampageTime => IsRampaging ? Mathf.Max(0f, _rampageEndTime - Time.time) : 0f;
        /// <summary>남은 시간의 비율. 게이지를 가득 채워 썼을 때의 시간이 1이다.</summary>
        public float RampageRatio => _rampageDuration > 0f ? RampageTime / _rampageDuration : 0f;

        public bool IsUltimateActive => IsRampaging;
        public float UltimateRatio => RampageRatio;
        public string UltimateLeft => $"{RampageTime:0.0}초";

        /// <summary>폭주를 시작한다. 무기는 폭주가 끝날 때 소모된다.</summary>
        public override void ExecuteUltimate(float power)
        {
            _rampageDuration = rampage.Duration + (Perks.Has(UltimatePerk.LongRampage) ? rampage.LongTime : 0f);
            RampageAsync(_rampageDuration * power, destroyCancellationToken).Forget();
        }

        protected override void Shoot(AimTarget target)
        {
            Vector3 direction = GetMuzzleToAim(target).normalized;
            ShowFlame(direction);
            Burn(MuzzlePosition, direction);
            RaiseFired();
        }

        // 다른 무기로 바꿔서 꺼져 있어도 시간은 계속 흐른다.
        private async UniTaskVoid RampageAsync(float duration, CancellationToken token)
        {
            IsRampaging = true;
            _rampageEndTime = Time.time + duration;
            CancelReload();
            Refill();

            bool isCanceled = await UniTask.WaitForSeconds(duration, cancellationToken: token)
                .SuppressCancellationThrow();
            if (isCanceled) return;

            IsRampaging = false;
            Deplete();
        }

        private bool IsRampagingWith(UltimatePerk perk) => IsRampaging && Perks.Has(perk);

        private void Update()
        {
            ParticleSystem.EmissionModule emission = flame.emission;
            emission.enabled = Time.time < _flameEndTime;
        }

        private void ShowFlame(Vector3 direction)
        {
            _flameEndTime = Time.time + FireInterval + FlameGraceTime;
            flame.transform.rotation = Quaternion.LookRotation(direction);

            ParticleSystem.MainModule main = flame.main;
            main.startSpeed = SprayRange / main.startLifetime.constantMax;
            ParticleSystem.ShapeModule shape = flame.shape;
            shape.angle = SpreadAngle;
        }

        private void Burn(Vector3 origin, Vector3 direction)
        {
            // 적은 Update에서 움직이므로, 콜라이더를 현재 위치로 맞춘 뒤 검사한다.
            Physics.SyncTransforms();
            int count = Physics.OverlapSphereNonAlloc(origin, SprayRange, _colliders, hitLayers, QueryTriggerInteraction.Ignore);

            _burned.Clear();
            for (int i = 0; i < count; i++)
            {
                IDamageable victim = GetVictim(_colliders[i]);
                if (victim == null || !victim.IsAlive || _burned.Contains(victim)) continue;
                if (!IsInFlame(_colliders[i], origin, direction, out Vector3 point)) continue;

                _burned.Add(victim);
                float damage = victim is EnemyProjectile ? Damage * BulletDamageRate : Damage;
                victim.TakeDamage(new DamageInfo(damage, point, direction, shield: ShieldRule));
                if (victim is EnemyHealth { IsAlive: true } health)
                {
                    var enemy = _colliders[i].GetComponentInParent<Enemy>();
                    PoisonEffect.Renew(poisonPrefab, enemy, this, PoisonDamage, PoisonDuration, ShieldRule);
                    if (IsRampagingWith(UltimatePerk.Execution) && !enemy.Data.IsBoss && health.Ratio < rampage.ExecuteRatio)
                        health.TakeDamage(new DamageInfo(health.Current, point, direction, shield: ShieldRule.Ignore));
                }

                RaiseHit();
            }
        }

        // 적은 몸통과 약점의 콜라이더가 함께 잡히므로, 적 하나를 한 번만 태우도록 체력을 기준으로 삼는다.
        private static IDamageable GetVictim(Collider target)
        {
            var enemy = target.GetComponentInParent<Enemy>();
            return enemy != null ? enemy.Health : target.GetComponentInParent<IDamageable>();
        }

        /// <summary>콜라이더가 원뿔 모양의 불길에 닿았는지 확인한다.</summary>
        /// <param name="point">불길의 중심선에 가장 가까운 지점</param>
        private bool IsInFlame(Collider target, Vector3 origin, Vector3 direction, out Vector3 point)
        {
            float distance = Vector3.Dot(target.bounds.center - origin, direction);
            point = target.ClosestPoint(origin + direction * Mathf.Clamp(distance, 0f, SprayRange));

            Vector3 offset = point - origin;
            return offset.magnitude <= SprayRange
                && Vector3.Angle(direction, offset) <= SpreadAngle
                && !IsBlocked(origin, offset);
        }

        // 불길은 적을 뚫고 번지지만 벽은 지나가지 못한다.
        private bool IsBlocked(Vector3 origin, Vector3 offset)
        {
            int count = Physics.RaycastNonAlloc(origin, offset.normalized, _hits, offset.magnitude, hitLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (_hits[i].collider.GetComponentInParent<IDamageable>() == null) return true;

            return false;
        }
    }
}
