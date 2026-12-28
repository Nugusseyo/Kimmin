using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JYG.Weapons
{
    public abstract class Weapon : MonoBehaviour, IWeapon
    {
        [Header("손잡이")]
        [Tooltip("캐릭터의 오른손과 왼손이 잡을 위치")]
        [SerializeField] private Transform rightGrip;
        [SerializeField] private Transform leftGrip;

        private readonly Dictionary<WeaponStatType, WeaponStat> _stats = new();
        private CancellationTokenSource _reloadCts;
        private float _nextFireTime;

        /// <summary>탄약, 장전 상태, 스탯 등 표시할 값이 바뀌면 발생한다.</summary>
        public event Action Changed;
        /// <summary>공격이 살아 있는 대상에 적중할 때마다 발생한다.</summary>
        public event Action<Weapon> Hit;
        /// <summary>투사체가 실제로 나가는 순간마다 발생한다.</summary>
        public event Action<Weapon> Fired;

        public Transform RightGrip => rightGrip;
        public Transform LeftGrip => leftGrip;
        public WeaponDataSO Data { get; private set; }
        public int CurrentAmmo { get; private set; }
        public int RemainingReloads { get; private set; }
        public bool IsReloading { get; private set; }
        public bool CanExecute => !IsReloading && CurrentAmmo > 0 && !IsCoolingDown;
        /// <summary>방금 쏴서 다음 발을 기다리는 상태.</summary>
        public bool IsCoolingDown => Time.time < _nextFireTime;
        /// <summary>총알과 장전 횟수를 모두 쓴 상태.</summary>
        public bool IsDepleted => CurrentAmmo <= 0 && RemainingReloads <= 0;

        public virtual float Damage => GetStat(WeaponStatType.Damage);
        public int ProjectileCount => Mathf.Max(1, Mathf.RoundToInt(GetStat(WeaponStatType.ProjectileCount)));
        public int MagazineSize => Mathf.Max(1, Mathf.RoundToInt(GetStat(WeaponStatType.MagazineSize)));
        public int ReloadCount => Mathf.RoundToInt(GetStat(WeaponStatType.ReloadCount));
        public float ReloadTime => GetStat(WeaponStatType.ReloadTime);
        public float ProjectileSpeed => GetStat(WeaponStatType.ProjectileSpeed);
        public float SpreadAngle => Mathf.Min(GetStat(WeaponStatType.SpreadAngle), WeaponDataSO.MaxSpreadAngle);
        public float GaugePerHit => GetStat(WeaponStatType.GaugePerHit);
        /// <summary>1초에 쏠 수 있는 최대 횟수. 0이면 제한이 없다.</summary>
        public float FireRate => GetStat(WeaponStatType.FireRate);

        /// <summary>SO의 기본값을 복사해 온다. 이후의 스탯 변동은 SO에 영향을 주지 않는다.</summary>
        public virtual void Init(WeaponDataSO data)
        {
            Data = data;

            _stats[WeaponStatType.Damage] = new WeaponStat(data.Damage);
            _stats[WeaponStatType.ProjectileCount] = new WeaponStat(data.ProjectileCount);
            _stats[WeaponStatType.MagazineSize] = new WeaponStat(data.MagazineSize);
            _stats[WeaponStatType.ReloadCount] = new WeaponStat(data.ReloadCount);
            _stats[WeaponStatType.ReloadTime] = new WeaponStat(data.ReloadTime);
            _stats[WeaponStatType.ProjectileSpeed] = new WeaponStat(data.ProjectileSpeed);
            _stats[WeaponStatType.SpreadAngle] = new WeaponStat(data.SpreadAngle);
            _stats[WeaponStatType.GaugePerHit] = new WeaponStat(data.GaugePerHit);
            _stats[WeaponStatType.FireRate] = new WeaponStat(data.FireRate);

            Refill();
        }

        /// <summary>총알과 장전 횟수를 가득 채운다.</summary>
        public void Refill()
        {
            CurrentAmmo = MagazineSize;
            RemainingReloads = ReloadCount;
            Changed?.Invoke();
        }

        /// <summary>탄약을 1발 쓰고, 탄창이 비어 있으면 장전한다. 실제 공격은 자식이 override해서 구현한다.</summary>
        public virtual void Execute()
        {
            if (IsCoolingDown) return;

            if (!CanExecute)
            {
                Reload();
                return;
            }

            CurrentAmmo--;
            StartCooldown();
            Changed?.Invoke();
        }

        public void Reload()
        {
            if (IsReloading || RemainingReloads <= 0 || CurrentAmmo >= MagazineSize) return;

            _reloadCts = new CancellationTokenSource();
            ReloadAsync(_reloadCts.Token).Forget();
        }

        /// <summary>진행 중인 장전을 취소한다. 장전 횟수는 줄지 않는다.</summary>
        public void CancelReload()
        {
            if (IsReloading) EndReload();
        }

        public void AddFlat(WeaponStatType type, float amount)
        {
            _stats[type].AddFlat(amount);
            Changed?.Invoke();
        }

        public void AddMultiplier(WeaponStatType type, float amount)
        {
            _stats[type].AddMultiplier(amount);
            Changed?.Invoke();
        }

        public void ResetUpgrades()
        {
            foreach (WeaponStat stat in _stats.Values)
                stat.ResetModifiers();

            CurrentAmmo = Mathf.Min(CurrentAmmo, MagazineSize);
            RemainingReloads = Mathf.Min(RemainingReloads, ReloadCount);
            Changed?.Invoke();
        }

        private void StartCooldown()
        {
            if (FireRate <= 0f) return;

            // 프레임 간격만큼 늦게 쏜 시간을 다음 발에서 빼 줘야 프레임과 상관없이 연사 속도가 일정하다.
            float lateness = Time.time - _nextFireTime;
            float startTime = lateness < Time.deltaTime ? _nextFireTime : Time.time;
            _nextFireTime = startTime + 1f / FireRate;
        }

        protected void RaiseHit() => Hit?.Invoke(this);
        protected void RaiseFired() => Fired?.Invoke(this);

        // UniTask는 비활성화돼도 멈추지 않는다. 보관한 무기는 그대로 계속 장전하고, 파괴될 때만 취소한다.
        protected virtual void OnDestroy()
        {
            EndReload();
        }

        private float GetStat(WeaponStatType type) => Mathf.Max(0f, _stats[type].Value);

        private async UniTaskVoid ReloadAsync(CancellationToken token)
        {
            IsReloading = true;
            Changed?.Invoke();

            bool isCanceled = await UniTask.WaitForSeconds(ReloadTime, cancellationToken: token)
                .SuppressCancellationThrow();
            if (isCanceled) return;

            // 완료 시점에 차감하므로, 취소된 장전은 횟수를 쓰지 않는다.
            CurrentAmmo = MagazineSize;
            RemainingReloads--;
            EndReload();
        }

        /// <summary>진행 중인 장전을 끝내고 토큰을 정리한다.</summary>
        private void EndReload()
        {
            IsReloading = false;

            _reloadCts?.Cancel();
            _reloadCts?.Dispose();
            _reloadCts = null;

            Changed?.Invoke();
        }
    }
}
