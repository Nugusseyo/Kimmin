using Kimmin.UI;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 누르고 있는 동안 모았다가 떼면 쏘는 총(벌 스나이퍼). 덜 모으고 쏘면 그만큼 약하다.
    /// 입력을 받는 쪽이 누르는 동안 Charge를, 떼는 순간 Execute를 부른다. 모으지 않고 Execute만 부르면 온전한 위력으로 나간다.
    /// </summary>
    public class ChargeGun : Gun, IChargeWeapon
    {
        [Tooltip("거의 모으지 않고 쐈을 때의 피해 비율")]
        [SerializeField, Range(0f, 1f)] private float minPower = 0.15f;
        [Tooltip("쏜 뒤 다시 모으기 시작할 때까지의 시간")]
        [SerializeField, Min(0f)] private float recovery = 0.3f;

        // 마지막으로 쏜 발의 위력. 명중을 알리는 동안에는 맞은 탄환의 위력이 된다.
        private float _shotPower = 1f;

        public float ChargeRatio { get; private set; }
        public float Recovery => recovery;
        public override float Damage => base.Damage * _shotPower;

        /// <summary>누르고 있는 동안 매 프레임 부른다. 쏠 수 없는 상태면 모으지 않는다.</summary>
        /// <param name="chargeTime">다 모으는 데 걸리는 시간(초)</param>
        public void Charge(float chargeTime)
        {
            if (!CanExecute) CancelCharge();
            else ChargeRatio = Mathf.Min(1f, ChargeRatio + Time.deltaTime / Mathf.Max(0.05f, chargeTime));
        }

        /// <summary>모으던 것을 쏘지 않고 버린다.</summary>
        public void CancelCharge() => ChargeRatio = 0f;

        public override void Execute()
        {
            if (CanExecute) _shotPower = ChargeRatio > 0f ? Mathf.Lerp(minPower, 1f, ChargeRatio) : 1f;
            CancelCharge();
            base.Execute();
        }

        // 약점과 관통 피해는 맞는 순간의 Damage로 계산하므로, 날아가는 사이 다음 발을 쏴도 그 탄환의 위력으로 알린다.
        protected override void ShootOne(Vector3 origin, Quaternion rotation, AimTarget target, float distance)
        {
            float power = _shotPower;
            Projectile projectile = Instantiate(Data.ProjectilePrefab, origin, rotation);
            projectile.Init(Damage, ProjectileSpeed, target, distance, () =>
            {
                float latest = _shotPower;
                _shotPower = power;
                RaiseHit();
                _shotPower = latest;
            });
        }

        // 모으다가 다른 무기로 바꾸면 처음부터 다시 모은다.
        private void OnDisable() => CancelCharge();
    }
}
