using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JYG.Weapons
{
    /// <summary>
    /// 총을 쏠 때마다 반동으로 온몸이 젤리처럼 출렁이게 한다.
    /// 관절마다 스프링을 두고 이웃끼리 이어서, 가슴으로 들어온 반동이 머리와 골반으로 번진다.
    /// </summary>
    public class JellyRecoil : MonoBehaviour
    {
        // 프레임이 낮아도 스프링이 튀지 않도록 계산을 잘게 나눈다.
        private const float MaxStep = 0.01f;

        [Serializable]
        private struct Joint
        {
            public Transform bone;
            [Tooltip("쏘는 순간 직접 받는 반동의 비율. 음수면 반대로 꺾인다")]
            public float kick;
        }

        [SerializeField] private WeaponController weaponController;
        [Tooltip("전체 세기. 0이면 반동이 없다")]
        [SerializeField, Min(0f)] private float strength = 1f;

        [Header("관절")]
        [Tooltip("골반부터 머리까지 순서대로")]
        [SerializeField] private Joint[] joints;
        [Tooltip("뒤로 젖혀지는, 옆으로 비틀리는, 좌우로 기우는 각도")]
        [SerializeField] private Vector3 bendAngle = new(30f, 18f, 20f);
        [Tooltip("관절 하나가 꺾일 수 있는 최대 각도")]
        [SerializeField, Min(1f)] private float maxBend = 40f;
        [Tooltip("1초에 출렁이는 횟수. 낮을수록 흐물거린다")]
        [SerializeField, Min(0.1f)] private float frequency = 1.7f;
        [Tooltip("0에 가까울수록 오래 출렁인다")]
        [SerializeField, Range(0.02f, 1f)] private float damping = 0.14f;
        [Tooltip("이웃 관절로 번지는 정도")]
        [SerializeField, Range(0f, 2f)] private float spread = 0.5f;

        [Header("몸 전체")]
        [Tooltip("골반이 밀려나는 거리(m). z가 음수면 뒤로 밀린다")]
        [SerializeField] private Vector3 hipsKick = new(0f, -0.04f, -0.14f);
        [Tooltip("몸이 눌렸다 늘어나는 비율")]
        [SerializeField, Range(0f, 0.5f)] private float squash = 0.06f;

        [Header("총")]
        [Tooltip("몸이 출렁일 때 총이 가슴을 따라 움직이는 정도. 낮으면 손이 총에 닿지 않을 수 있다")]
        [SerializeField, Range(0f, 1f)] private float gunFollow = 1f;
        [Tooltip("뒤로 밀리는 거리(m)")]
        [SerializeField, Min(0f)] private float gunKickBack = 0.06f;
        [Tooltip("총구가 들리는 각도")]
        [SerializeField, Min(0f)] private float gunKickUp = 16f;
        [SerializeField, Min(0.1f)] private float gunFrequency = 3.5f;
        [SerializeField, Range(0.02f, 1f)] private float gunDamping = 0.3f;

        private JellySpring[] _bends;
        private JellySpring _hips;
        private JellySpring _squash;
        private JellySpring _gun;
        private Vector3 _baseScale;

        private Vector3 _chestPosition;
        private Transform _gunTransform;
        private Vector3 _gunPosition;
        private Quaternion _gunRotation;

        /// <summary>팔꿈치와 무릎이 몸을 따라 흔들리는 정도.</summary>
        public Quaternion LimbSway { get; private set; } = Quaternion.identity;

        private void Awake()
        {
            _bends = new JellySpring[joints.Length];
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            weaponController.WeaponFired += OnWeaponFired;
        }

        private void OnDisable()
        {
            weaponController.WeaponFired -= OnWeaponFired;
            RestoreGun();
            transform.localScale = _baseScale;
            LimbSway = Quaternion.identity;
        }

        // 다음 프레임의 조준과 발사는 흔들리지 않은 총을 기준으로 해야 한다.
        private void Update()
        {
            RestoreGun();
        }

        private void OnWeaponFired(Weapon weapon)
        {
            float power = strength * weapon.Data.Recoil;

            // 총을 오른쪽에 들었으므로 뒤로 젖혀지면서 오른쪽으로 비틀린다. 매번 똑같지 않게 조금씩 섞는다.
            var bend = new Vector3(-bendAngle.x, bendAngle.y * Random.Range(0.4f, 1.2f), bendAngle.z * Random.Range(-1f, 1f));
            for (int i = 0; i < joints.Length; i++)
                _bends[i].Kick(bend * (joints[i].kick * power), frequency);

            _hips.Kick(hipsKick * power, frequency);
            _squash.Kick(new Vector3(0f, -squash * power, 0f), frequency);
            _gun.Kick(new Vector3(-gunKickUp, 0f, -gunKickBack) * power, gunFrequency);
        }

        private Transform Chest => joints[joints.Length / 2].bone;

        /// <summary>애니메이션과 조준으로 정해진 자세 위에 출렁임을 더한다. 뼈는 부르는 쪽에서 매 프레임 되돌려야 한다.</summary>
        public void ApplyBody(Quaternion aimYaw)
        {
            if (!isActiveAndEnabled || joints.Length == 0) return;

            Step(Time.deltaTime);

            _chestPosition = Chest.position;

            float stretch = Mathf.Clamp(1f + _squash.Value.y, 0.7f, 1.3f);
            float widen = 1f / Mathf.Sqrt(stretch);
            transform.localScale = Vector3.Scale(_baseScale, new Vector3(widen, stretch, widen));

            joints[0].bone.position += aimYaw * Vector3.ClampMagnitude(_hips.Value, 0.25f);

            for (int i = 0; i < joints.Length; i++)
            {
                Vector3 bend = Limit(_bends[i].Value);
                Quaternion rotation = aimYaw * Quaternion.AngleAxis(bend.magnitude, bend) * Quaternion.Inverse(aimYaw);
                joints[i].bone.rotation = rotation * joints[i].bone.rotation;
            }

            Vector3 sway = Limit(_bends[joints.Length / 2].Value) * 2f;
            LimbSway = Quaternion.AngleAxis(sway.magnitude, sway);
        }

        /// <summary>출렁인 가슴을 따라 총을 옮기고 반동을 준다. 몸의 위치가 모두 정해진 뒤에 부른다.</summary>
        public void ApplyGun()
        {
            Weapon weapon = weaponController.CurrentWeapon;
            if (!isActiveAndEnabled || joints.Length == 0 || weapon == null) return;

            _gunTransform = weapon.transform;
            _gunTransform.GetLocalPositionAndRotation(out _gunPosition, out _gunRotation);

            float up = Mathf.Clamp(_gun.Value.x, -30f, 30f);
            float back = Mathf.Clamp(_gun.Value.z, -0.25f, 0.25f);
            Vector3 bodyOffset = (Chest.position - _chestPosition) * gunFollow;
            _gunTransform.position += bodyOffset + _gunTransform.forward * back;

            // 방아쇠를 쥔 오른손을 축으로 총구가 들린다.
            Vector3 pivot = weapon.RightGrip != null ? weapon.RightGrip.position : _gunTransform.position;
            _gunTransform.RotateAround(pivot, _gunTransform.right, up);
        }

        private void Step(float deltaTime)
        {
            int count = Mathf.CeilToInt(deltaTime / MaxStep);
            for (int n = 0; n < count; n++)
            {
                float step = deltaTime / count;

                for (int i = 0; i < _bends.Length; i++)
                {
                    Vector3 pull = Vector3.zero;
                    if (i > 0) pull += _bends[i - 1].Value - _bends[i].Value;
                    if (i < _bends.Length - 1) pull += _bends[i + 1].Value - _bends[i].Value;
                    _bends[i].Step(step, frequency, damping, pull * spread);
                }

                _hips.Step(step, frequency, damping);
                _squash.Step(step, frequency, damping);
                _gun.Step(step, gunFrequency, gunDamping);
            }
        }

        // 연사로 반동이 쌓여도 관절이 꺾이지 않도록, 최대 각도에 가까울수록 덜 움직인다.
        private Vector3 Limit(Vector3 bend)
        {
            return bend * (maxBend / (maxBend + bend.magnitude));
        }

        private void RestoreGun()
        {
            if (_gunTransform == null) return;

            _gunTransform.SetLocalPositionAndRotation(_gunPosition, _gunRotation);
            _gunTransform = null;
        }
    }
}
