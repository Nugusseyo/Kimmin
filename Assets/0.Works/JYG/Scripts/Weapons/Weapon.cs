using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    public abstract class Weapon : MonoBehaviour, IWeapon, IHandheld
    {
        [Header("손잡이")]
        [Tooltip("오른손이 잡을 곳. 손끝이 이 위치에 닿고, 손은 앞(파란 축)을 향한다")]
        [SerializeField] private Transform rightGrip;
        [Tooltip("왼손이 잡을 곳. 손끝이 이 위치에 닿고, 손은 앞(파란 축)을 향한다")]
        [SerializeField] private Transform leftGrip;
        [Tooltip("이 무기를 들 때 캐릭터가 서는 위치를 옮기는 양 (오른쪽, 앞)")]
        [SerializeField] private Vector2 standOffset;

        [Header("소리")]
        [Tooltip("쏠 때마다 나는 소리. 비워 두면 Game 씬의 GameSounds에 있는 소리가 난다")]
        [SerializeField] private SoundCue fireSound = new();
        [Tooltip("쉬지 않고 쏘는 무기에 켠다. 쏘는 동안 발사음 하나를 끊지 않고 되풀이하고, 멈추면 서서히 끊는다")]
        [SerializeField] private bool loopFireSound;
        [Tooltip("들고 있는 채로 장전을 시작할 때 나는 소리. 비워 두면 Game 씬의 GameSounds에 있는 소리가 난다")]
        [SerializeField] private SoundCue reloadSound = new();

        private const float MinReloadTime = 0.01f;

        private readonly Dictionary<WeaponStatType, WeaponStat> _stats = new();
        private CancellationTokenSource _reloadCts;
        private float _nextFireTime;
        private float _boostedTimeRatio = 1f;
        private float _boostEndTime;

        /// <summary>탄약, 장전 상태, 스탯 등 표시할 값이 바뀌면 발생한다.</summary>
        public event Action Changed;
        /// <summary>공격이 살아 있는 대상에 적중할 때마다 발생한다.</summary>
        public event Action<Weapon> Hit;
        /// <summary>투사체가 실제로 나가는 순간마다 발생한다.</summary>
        public event Action<Weapon> Fired;
        /// <summary>장전을 시작하는 순간 발생한다.</summary>
        public event Action<Weapon> ReloadStarted;
        /// <summary>총알이 남아 있어도 무기를 통째로 소모한 순간 발생한다. 쏴서 다 쓴 경우에는 발생하지 않는다.</summary>
        public event Action<Weapon> Depleted;

        public Transform RightGrip => rightGrip;
        public Transform LeftGrip => leftGrip;
        public Vector2 StandOffset => standOffset;
        public SoundCue FireSound => fireSound;
        public bool LoopFireSound => loopFireSound;
        public SoundCue ReloadSound => reloadSound;
        public WeaponDataSO Data { get; private set; }

        /// <summary>이 무기를 강화해서 궁극기에 붙은 효과.</summary>
        public UltimatePerks Perks { get; } = new();
        public int CurrentAmmo { get; private set; }
        public int RemainingReloads { get; private set; }
        public bool IsReloading { get; private set; }
        public bool CanExecute => !IsAutoFiring && !IsReloading && CurrentAmmo > 0 && !IsCoolingDown;
        /// <summary>방금 쏘거나 꺼내서 다음 발을 기다리는 상태.</summary>
        public bool IsCoolingDown => Time.time < _nextFireTime;
        /// <summary>캣닢처럼 잠깐 빨리 쏘고 빨리 장전하게 하는 효과가 이어지는 중인지.</summary>
        public bool IsBoosted => Time.time < _boostEndTime;
        /// <summary>총알과 장전 횟수를 모두 쓴 상태.</summary>
        public bool IsDepleted => CurrentAmmo <= 0 && RemainingReloads <= 0;
        /// <summary>누르지 않아도 스스로 쏘는 상태. 그동안에는 직접 쏠 수 없다.</summary>
        public virtual bool IsAutoFiring => false;
        /// <summary>쏴도 총알이 줄지 않는 상태.</summary>
        public virtual bool IsAmmoFree => false;
        /// <summary>이 무기의 궁극기. 궁극기가 없는 무기는 null이다.</summary>
        public virtual UltimateDataSO Ultimate => null;
        /// <summary>이미 쓴 궁극기가 이어지는 중이면 false다.</summary>
        public virtual bool CanUseUltimate => true;

        public virtual float Damage => GetStat(WeaponStatType.Damage);
        /// <summary>방금 맞힌 공격 하나의 피해. Hit을 알리는 동안에 읽는다. 쏠 때마다 위력이 다른 무기만 override한다.</summary>
        public virtual float HitDamage => Damage;
        /// <summary>쉴드가 남은 적을 맞혔을 때 피해가 들어가는 방식. 쉴드에 강한 무기만 override한다.</summary>
        public virtual ShieldRule ShieldRule => ShieldRule.Absorb;
        public int ProjectileCount => Mathf.Max(1, Mathf.RoundToInt(GetStat(WeaponStatType.ProjectileCount)));
        public int MagazineSize => Mathf.Max(1, Mathf.RoundToInt(GetStat(WeaponStatType.MagazineSize)));
        public int ReloadCount => Mathf.RoundToInt(GetStat(WeaponStatType.ReloadCount));
        /// <summary>장전에 걸리는 시간(초). 장전하는 도중에 바뀌면 남은 만큼만 새 빠르기로 이어진다.</summary>
        public virtual float ReloadTime => GetStat(WeaponStatType.ReloadTime) * BoostRatio;
        public float ProjectileSpeed => GetStat(WeaponStatType.ProjectileSpeed);
        public virtual float SpreadAngle => Mathf.Min(GetStat(WeaponStatType.SpreadAngle), WeaponDataSO.MaxSpreadAngle);
        public virtual float GaugePerHit => GetStat(WeaponStatType.GaugePerHit);
        /// <summary>한 발 쏘고 다음 발을 쏠 수 있을 때까지의 시간(초).</summary>
        public virtual float FireInterval =>
            Mathf.Max(WeaponDataSO.MinFireInterval, GetStat(WeaponStatType.FireInterval) * BoostRatio);
        public int PeckCount => Mathf.Max(1, Mathf.RoundToInt(GetStat(WeaponStatType.PeckCount)));
        public float PeckRate => Mathf.Max(0.1f, GetStat(WeaponStatType.PeckRate));
        public int ChainCount => Mathf.RoundToInt(GetStat(WeaponStatType.ChainCount));
        public float ChargeTime => GetStat(WeaponStatType.ChargeTime);
        public float MinChargePower => GetStat(WeaponStatType.MinChargePower);
        public float MaxChargePower => GetStat(WeaponStatType.MaxChargePower);
        public float PoisonDamage => GetStat(WeaponStatType.PoisonDamage);
        public float PoisonDuration => GetStat(WeaponStatType.PoisonDuration);
        public virtual float SprayRange => GetStat(WeaponStatType.SprayRange);
        /// <summary>적이 쏜 탄환에 주는 피해의 배수.</summary>
        public float BulletDamageRate => GetStat(WeaponStatType.BulletDamageRate);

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
            _stats[WeaponStatType.FireInterval] = new WeaponStat(data.FireInterval);
            _stats[WeaponStatType.PeckCount] = new WeaponStat(data.PeckCount);
            _stats[WeaponStatType.PeckRate] = new WeaponStat(data.PeckRate);
            _stats[WeaponStatType.ChainCount] = new WeaponStat(data.ChainCount);
            _stats[WeaponStatType.ChargeTime] = new WeaponStat(data.ChargeTime);
            _stats[WeaponStatType.MinChargePower] = new WeaponStat(data.MinChargePower);
            _stats[WeaponStatType.MaxChargePower] = new WeaponStat(data.MaxChargePower);
            _stats[WeaponStatType.PoisonDamage] = new WeaponStat(data.PoisonDamage);
            _stats[WeaponStatType.PoisonDuration] = new WeaponStat(data.PoisonDuration);
            _stats[WeaponStatType.SprayRange] = new WeaponStat(data.SprayRange);
            _stats[WeaponStatType.BulletDamageRate] = new WeaponStat(data.BulletDamageRate);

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
            if (IsAutoFiring || IsCoolingDown) return;

            if (!CanExecute)
            {
                Reload();
                return;
            }

            SpendRound();
        }

        /// <summary>한 발 쏜 것으로 친다. 총알을 줄이고 다음 발까지 기다리게 한다.</summary>
        protected void SpendRound()
        {
            if (!IsAmmoFree) CurrentAmmo--;
            StartCooldown();
            Changed?.Invoke();
        }

        /// <summary>공격 버튼을 뗐을 때 부른다. 떼는 순간에 쏘는 무기만 override한다.</summary>
        public virtual void Release()
        {
        }

        /// <summary>쏘려던 동작을 쏘지 않고 그만둔다. 플레이어가 죽어 조작이 막힐 때 부른다.</summary>
        public virtual void CancelAttack()
        {
        }

        /// <summary>궁극기를 쓴다. 쓴 무기는 소모되므로, override하면 효과를 낸 다음 base를 부른다.</summary>
        /// <param name="power">소모한 게이지의 비율(0~1). 클수록 세다</param>
        public virtual void ExecuteUltimate(float power)
        {
            Deplete();
        }

        /// <summary>탄창을 가득 채우는 대신 장전 횟수를 모두 없앤다. 이 탄창을 다 쏠 때까지 장전할 수 없다.</summary>
        protected void LoadLastMagazine()
        {
            CancelReload();
            CurrentAmmo = MagazineSize;
            RemainingReloads = 0;
            Changed?.Invoke();
        }

        /// <summary>남은 총알과 장전 횟수를 모두 없앤다. 다 쓴 무기처럼 다음 무기로 교체된다.</summary>
        public void Deplete()
        {
            CancelReload();
            CurrentAmmo = 0;
            RemainingReloads = 0;
            Depleted?.Invoke(this);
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

        /// <summary>duration초 동안 발사 간격과 장전 시간에 timeRatio를 곱한다. 이미 쏘고 기다리던 시간도 함께 줄어든다.</summary>
        /// <param name="timeRatio">0.4면 걸리는 시간이 40%로 줄어 2.5배 빨라진다</param>
        public void Boost(float timeRatio, float duration)
        {
            _boostedTimeRatio = timeRatio;
            _boostEndTime = Time.time + duration;
            _nextFireTime = Mathf.Min(_nextFireTime, Time.time + FireInterval);
        }

        /// <summary>꺼내자마자 나가지 않도록 발사 간격만큼 기다리게 한다. 간격이 짧은 무기도 minDelay초는 기다린다.</summary>
        public void DelayFire(float minDelay)
        {
            _nextFireTime = Mathf.Max(_nextFireTime, Time.time + Mathf.Max(minDelay, FireInterval));
        }

        private float BoostRatio => IsBoosted ? _boostedTimeRatio : 1f;

        private void StartCooldown()
        {
            // 프레임 간격만큼 늦게 쏜 시간을 다음 발에서 빼 줘야 프레임과 상관없이 연사 속도가 일정하다.
            float lateness = Time.time - _nextFireTime;
            float startTime = lateness < Time.deltaTime ? _nextFireTime : Time.time;
            _nextFireTime = startTime + FireInterval;
        }

        protected void RaiseHit() => Hit?.Invoke(this);
        protected void RaiseFired() => Fired?.Invoke(this);

        // UniTask는 비활성화돼도 멈추지 않는다. 보관한 무기는 그대로 계속 장전하고, 파괴될 때만 취소한다.
        protected virtual void OnDestroy()
        {
            EndReload();
        }

        /// <summary>강화까지 적용한 스탯. 캣닢이나 궁극기처럼 잠깐 바뀌는 효과는 들어 있지 않다.</summary>
        public float GetStat(WeaponStatType type) => Mathf.Max(0f, _stats[type].Value);

        private async UniTaskVoid ReloadAsync(CancellationToken token)
        {
            IsReloading = true;
            Changed?.Invoke();
            ReloadStarted?.Invoke(this);

            // 장전하는 도중에 빠르기가 바뀔 수 있어, 걸린 시간 대신 채운 비율을 센다.
            for (float progress = 0f; progress < 1f; progress += Time.deltaTime / Mathf.Max(MinReloadTime, ReloadTime))
            {
                bool isCanceled = await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow();
                if (isCanceled) return;
            }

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
