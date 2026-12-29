using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using JYG.Items;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 강아지를 쏘는 런처. 궁극기를 쓰면 난사해서, 정해진 횟수만큼 가까운 적들을 스스로 조준해 한 마리씩 쏜다.
    /// 다른 무기로 바꾸거나 엄폐하면 남은 난사는 멈췄다가 다시 들거나 일어날 때 이어진다.
    /// </summary>
    public class DogLauncher : Launcher, ILastingUltimate
    {
        [Header("궁극기")]
        [SerializeField] private BarrageDataSO barrage;

        private WeaponController _controller;
        private bool _isBarraging;
        private int _volleys;
        private int _volleysLeft;
        private float _volleyWait;
        private float _power;
        // 난사로 쏜 강아지가 맞은 것을 알리는 동안에만 들어 있다.
        private float? _barrageHitDamage;
        private bool _isErasingShield;

        public override UltimateDataSO Ultimate => barrage;
        public override bool CanUseUltimate => !_isBarraging;
        public override bool IsAutoFiring => _isBarraging;
        public override float ReloadTime => _isBarraging ? Mathf.Min(base.ReloadTime, barrage.ReloadTime) : base.ReloadTime;
        public override float HitDamage => _barrageHitDamage ?? base.HitDamage;
        public override ShieldRule ShieldRule => _isErasingShield ? ShieldRule.Break : base.ShieldRule;
        public override float GaugePerHit => _barrageHitDamage.HasValue ? 0f : base.GaugePerHit;

        public bool IsUltimateActive => _isBarraging;
        public float UltimateRatio => _volleys > 0 ? (float)_volleysLeft / _volleys : 0f;
        public string UltimateLeft => $"{_volleysLeft}번";

        public override void Init(WeaponDataSO data)
        {
            base.Init(data);
            _controller = GetComponentInParent<WeaponController>();
        }

        /// <summary>난사를 시작한다. 무기는 다 쏜 다음에 소모된다.</summary>
        public override void ExecuteUltimate(float power)
        {
            _isBarraging = true;
            _power = power;
            _volleys = Perks.Has(UltimatePerk.ExtraVolleys) ? barrage.ExtraVolleys : barrage.Volleys;
            _volleysLeft = _volleys;
            _volleyWait = barrage.StartDelay;
            CancelReload();
            Refill();
        }

        // 들고 있지 않은 동안에는 꺼져 있으므로 저절로 멈춘다.
        private void Update()
        {
            if (!_isBarraging || _controller.IsLowered) return;

            _volleyWait -= Time.deltaTime;
            if (_volleyWait > 0f || IsCoolingDown) return;

            if (_volleysLeft > 0) FireVolley();
            else EndBarrage();
        }

        private void OnDisable()
        {
            StopLooking();
        }

        private void FireVolley()
        {
            _volleysLeft--;
            // 프레임 간격만큼 늦게 쏜 시간을 다음에서 빼 줘야 프레임과 상관없이 정해진 시간에 끝난다.
            float lateness = Mathf.Min(-_volleyWait, Time.deltaTime);
            float interval = barrage.Duration / _volleys;
            _volleyWait = (_volleysLeft > 0 ? interval : interval - barrage.StartDelay) - lateness;

            List<Enemy> enemies = EnemyQuery.FindNearest(
                transform.position, barrage.MaxTargets + barrage.TargetsPerStage * Perks.Stage, _ => true);
            if (enemies.Count == 0) return;

            List<AimTarget> targets = enemies.ConvertAll(enemy =>
                new AimTarget(enemy.Health, enemy.AttachPoint, enemy.AttachPoint.position));
            Aim.LookAt(targets[0]);

            // 한 발 쏠 때마다 장전하는 모습이 나오도록 총알은 쓰되, 횟수가 모자라 멈추지 않게 매번 가득 채운다.
            Refill();
            SpendRound();
            PlayFire();
            bool isErasing = _volleysLeft == 0 && Perks.Has(UltimatePerk.ShieldErase);
            LaunchAsync(targets, isErasing, destroyCancellationToken).Forget();
            if (_volleysLeft > 0) Reload();
        }

        private async UniTaskVoid LaunchAsync(List<AimTarget> targets, bool isErasing, CancellationToken token)
        {
            bool isCanceled = await UniTask.WaitForSeconds(LaunchDelay, cancellationToken: token)
                .SuppressCancellationThrow();
            if (isCanceled) return;

            for (int i = 0; i < targets.Count; i++)
            {
                float side = (i - (targets.Count - 1) * 0.5f) * barrage.MuzzleSpacing;
                bool isBig = i == 0 && Perks.Has(UltimatePerk.BigDog);
                Launch(targets[i], MuzzlePosition + transform.right * side, isBig, isErasing);
            }

            RaiseFired();
        }

        private void Launch(AimTarget target, Vector3 origin, bool isBig, bool isErasing)
        {
            Vector3 toTarget = target.Position - origin;
            float damage = Damage * _power * (isBig ? barrage.BigDogDamage : 1f);
            float speed = ProjectileSpeed * (Perks.Has(UltimatePerk.FastShells) ? barrage.FastShellSpeed : 1f);
            Projectile dog = Instantiate(Data.ProjectilePrefab, origin, Quaternion.LookRotation(toTarget));
            if (isBig) dog.transform.localScale *= barrage.BigDogScale;
            if (isErasing) dog.ShieldRule = ShieldRule.Break;
            Flatten(dog);
            dog.Init(damage, speed, target, toTarget.magnitude, () => RaiseBarrageHit(damage, isErasing));
        }

        // 난사가 끝난 뒤에 맞는 강아지도 있으므로, 쏠 때의 피해로 알린다.
        private void RaiseBarrageHit(float damage, bool isErasing)
        {
            _barrageHitDamage = damage;
            _isErasingShield = isErasing;
            RaiseHit();
            _barrageHitDamage = null;
            _isErasingShield = false;
        }

        protected override void ShootOne(Vector3 origin, Quaternion rotation, AimTarget target, float distance)
        {
            Projectile dog = Instantiate(Data.ProjectilePrefab, origin, rotation);
            Flatten(dog);
            dog.Init(Damage, ProjectileSpeed, target, distance, RaiseHit);
        }

        // 빠른 포탄은 높이 뜨지 않고 낮게 뻗는다.
        private void Flatten(Projectile dog)
        {
            if (dog is ArcProjectile arc && Perks.Has(UltimatePerk.FastShells)) arc.ArcScale = barrage.FastShellArc;
        }

        private void EndBarrage()
        {
            _isBarraging = false;
            StopLooking();
            Deplete();
        }

        private void StopLooking()
        {
            if (Aim != null) Aim.LookAt(default);
        }
    }
}
