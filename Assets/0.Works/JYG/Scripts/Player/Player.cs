using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>플레이어의 체력, 무기, 스킬을 연결한다. 총이 적중하면 게이지가 차고, 죽으면 조작을 막는다.</summary>
    [RequireComponent(typeof(PlayerHealth), typeof(WeaponInput), typeof(SkillGauge))]
    public class Player : MonoBehaviour
    {
        [Tooltip("적이 노리는 위치. EnemySpawner의 Target Point에 연결한다")]
        [SerializeField] private Transform aimPoint;

        private WeaponInput _weaponInput;
        private WeaponController _weaponController;
        private SkillGauge _skillGauge;

        public PlayerHealth Health { get; private set; }
        public Transform AimPoint => aimPoint;

        private void Awake()
        {
            Health = GetComponent<PlayerHealth>();
            _weaponInput = GetComponent<WeaponInput>();
            _weaponController = GetComponent<WeaponController>();
            _skillGauge = GetComponent<SkillGauge>();
        }

        private void OnEnable()
        {
            Health.Died += OnDied;
            _weaponController.WeaponHit += OnWeaponHit;
        }

        private void OnDisable()
        {
            Health.Died -= OnDied;
            _weaponController.WeaponHit -= OnWeaponHit;
        }

        private void OnWeaponHit(Weapon weapon)
        {
            _skillGauge.Add(weapon.GaugePerHit);
        }

        private void OnDied()
        {
            _weaponInput.enabled = false;
        }
    }
}
