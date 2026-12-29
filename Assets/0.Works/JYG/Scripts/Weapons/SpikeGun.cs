using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 가시를 흩뿌리는 산탄총. 궁극기를 쓰면 탄창을 가득 채우고, 그 탄창을 다 쏠 때까지 총알 대신 바닥에서 가시가 솟게 한다.
    /// 다른 무기로 바꿔도 남은 총알만큼 이어진다.
    /// </summary>
    public class SpikeGun : Gun, ILastingUltimate
    {
        [Header("궁극기")]
        [SerializeField] private GroundSpikesDataSO groundSpikes;

        private float _power;

        public override UltimateDataSO Ultimate => groundSpikes;
        public override bool CanUseUltimate => !IsUltimateActive;
        public override float Damage => IsUltimateActive ? base.Damage * (1f + groundSpikes.DamageBonus * _power) : base.Damage;
        public override float FireInterval => IsUltimateActive ? Mathf.Min(base.FireInterval,
            Perks.Has(UltimatePerk.QuickSpikes) ? groundSpikes.QuickInterval : groundSpikes.FireInterval) : base.FireInterval;

        public bool IsUltimateActive { get; private set; }
        public float UltimateRatio => (float)CurrentAmmo / MagazineSize;
        public string UltimateLeft => $"{CurrentAmmo}발";

        /// <summary>바닥 가시를 쓰기 시작한다. 무기는 탄창을 다 쏜 다음에 소모된다.</summary>
        public override void ExecuteUltimate(float power)
        {
            _power = power;
            IsUltimateActive = true;
            LoadLastMagazine();
        }

        public override void Execute()
        {
            base.Execute();
            if (!IsUltimateActive || CurrentAmmo > 0) return;

            IsUltimateActive = false;
            Deplete();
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
            spikes.Init(groundSpikes, Perks, reach, Damage * ProjectileCount * groundSpikes.DamageRatio);
            RaiseFired();
        }
    }
}
