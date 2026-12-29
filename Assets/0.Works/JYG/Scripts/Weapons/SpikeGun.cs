using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 가시를 흩뿌리는 산탄총. 궁극기를 쓰면 정해진 시간 동안 총알을 쓰지 않고, 총알 대신 바닥에서 가시가 솟게 한다.
    /// 그동안 플레이어는 다치지 않고, 때린 적은 몸의 가시에 되찔린다. 다른 무기로 바꿔도 시간이 남은 만큼 이어진다.
    /// </summary>
    public class SpikeGun : Gun, ILastingUltimate
    {
        [Header("궁극기")]
        [SerializeField] private GroundSpikesDataSO groundSpikes;

        private readonly Dictionary<Enemy, float> _nextCounterTimes = new();
        private float _power;
        private float _ultimateDuration;
        private float _ultimateEndTime;

        /// <summary>플레이어를 때린 적을 되찌른 순간 발생한다.</summary>
        public event Action<Enemy> Countered;

        public override UltimateDataSO Ultimate => groundSpikes;
        public override bool CanUseUltimate => !IsUltimateActive;
        public override bool IsAmmoFree => IsUltimateActive;
        public override float Damage => IsUltimateActive ? base.Damage * (1f + groundSpikes.DamageBonus * _power) : base.Damage;
        public override float FireInterval => IsUltimateActive ? Mathf.Min(base.FireInterval,
            Perks.Has(UltimatePerk.QuickSpikes) ? groundSpikes.QuickInterval : groundSpikes.FireInterval) : base.FireInterval;

        public bool IsUltimateActive { get; private set; }
        /// <summary>궁극기가 끝날 때까지 남은 시간(초).</summary>
        public float UltimateTime => IsUltimateActive ? Mathf.Max(0f, _ultimateEndTime - Time.time) : 0f;
        public float UltimateRatio => _ultimateDuration > 0f ? UltimateTime / _ultimateDuration : 0f;
        public string UltimateLeft => $"{UltimateTime:0.0}초";

        // 산탄 한 발이 모두 맞았을 때의 피해. 궁극기의 피해는 모두 이것에 비례한다.
        private float VolleyDamage => Damage * ProjectileCount;

        /// <summary>가시를 두른다. 무기는 시간이 다 되면 소모된다.</summary>
        public override void ExecuteUltimate(float power)
        {
            _power = power;
            _ultimateDuration = groundSpikes.Duration + groundSpikes.TimePerStage * Perks.Stage;
            ArmAsync(_ultimateDuration, destroyCancellationToken).Forget();
        }

        protected override void Shoot(AimTarget target)
        {
            if (!IsUltimateActive)
            {
                base.Shoot(target);
                return;
            }

            // 플레이어의 발밑에서 시작해 땅을 따라 번지므로, 조준한 곳의 높이는 버린다.
            Vector3 origin = Aim.transform.position;
            Vector3 toAim = Vector3.ProjectOnPlane(GetAimPosition(target) - origin, Vector3.up);
            float reach = Mathf.Clamp(toAim.magnitude + groundSpikes.Overshoot, groundSpikes.MinReach, groundSpikes.MaxReach);

            GroundSpikes spikes = Instantiate(groundSpikes.SpikesPrefab, origin, Quaternion.LookRotation(toAim));
            spikes.Init(groundSpikes, Perks, reach, VolleyDamage * groundSpikes.DamageRatio);
            RaiseFired();
        }

        // 다른 무기로 바꿔서 꺼져 있어도 시간은 계속 흐른다.
        private async UniTaskVoid ArmAsync(float duration, CancellationToken token)
        {
            var health = Aim.GetComponent<PlayerHealth>();
            IsUltimateActive = true;
            _ultimateEndTime = Time.time + duration;
            health.IsInvincible = true;
            health.Blocked += Counter;
            CancelReload();
            Refill();

            bool isCanceled = await UniTask.WaitForSeconds(duration, cancellationToken: token)
                .SuppressCancellationThrow();
            if (isCanceled) return;

            health.Blocked -= Counter;
            health.IsInvincible = false;
            _nextCounterTimes.Clear();
            IsUltimateActive = false;
            Deplete();
        }

        // 쏜 적이 이미 쓰러졌는데 뒤늦게 날아온 것은 막기만 한다.
        private void Counter(DamageInfo attack)
        {
            Enemy enemy = attack.Attacker;
            if (enemy == null || !enemy.IsAlive) return;
            if (_nextCounterTimes.TryGetValue(enemy, out float nextTime) && Time.time < nextTime) return;

            _nextCounterTimes[enemy] = Time.time + groundSpikes.CounterInterval;
            Vector3 point = enemy.AttachPoint.position;
            enemy.Health.TakeDamage(new DamageInfo(VolleyDamage * groundSpikes.CounterRatio, point, point - Aim.transform.position));
            Countered?.Invoke(enemy);
        }
    }
}
