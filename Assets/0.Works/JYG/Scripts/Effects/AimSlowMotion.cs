using JCJ;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JYG.Weapons
{
    /// <summary>
    /// 벌 스나이퍼로 조준하는 동안 시간과 효과음을 늦추고 화면에 표시한다. 조준점과 힘이 모이는 빠르기, 배경 음악은 그대로다.
    /// 쏘거나 그만두면 제 빠르기로 돌아온다.
    /// </summary>
    [RequireComponent(typeof(WeaponController), typeof(WeaponAim))]
    public class AimSlowMotion : MonoBehaviour
    {
        [Tooltip("조준하는 동안의 시간 배속. 히트스톱(0.05, 0.25)이나 컷인(0.15)과는 다른 값이어야 한다")]
        [SerializeField, Range(0.05f, 1f)] private float timeScale = 0.35f;
        [Tooltip("조준하는 동안 효과음의 빠르기. 낮을수록 느리고 낮은 소리가 난다")]
        [SerializeField, Range(0.1f, 1f)] private float soundSpeed = 0.5f;
        [Tooltip("느려지는 데 걸리는 시간. 실제로 흐르는 시간(초)이다")]
        [SerializeField, Min(0.01f)] private float enterTime = 0.15f;
        [Tooltip("쏘고 나서 제 빠르기로 돌아오는 시간. 실제로 흐르는 시간(초)이다")]
        [SerializeField, Min(0.01f)] private float exitTime = 0.25f;

        [Header("화면 효과")]
        [Tooltip("느려진 동안 입히는 후처리. 이 오브젝트의 레이어는 조준경 안에는 입히지 않는다")]
        [SerializeField] private Volume volume;
        [SerializeField] private SlowMotionGraphic graphic;

        private WeaponController _controller;
        private WeaponAim _aim;
        // 느려진 정도. 0이면 평소, 1이면 다 느려진 상태다.
        private float _amount;

        private void Awake()
        {
            _controller = GetComponent<WeaponController>();
            _aim = GetComponent<WeaponAim>();
        }

        private void Start()
        {
            Camera view = Camera.main;
            if (view != null) view.GetUniversalAdditionalCameraData().volumeLayerMask |= 1 << volume.gameObject.layer;
            Apply(0f);
        }

        private void Update()
        {
            // 상점이나 설정이 시간을 멈춘 동안에는 그대로 두었다가 이어 간다.
            if (Time.timeScale == 0f) return;
            // 다른 화면이 닫히며 1로 되돌려 놓았으면 처음부터 다시 느려진다.
            if (Time.timeScale == 1f && _amount > 0f) Apply(0f);

            bool isAiming = _controller.CurrentWeapon is SniperGun { IsCharging: true };
            float target = isAiming ? 1f : 0f;
            if (_amount == 0f && target == 0f) return;

            Apply(Mathf.MoveTowards(_amount, target, Time.unscaledDeltaTime / (isAiming ? enterTime : exitTime)));
        }

        private void LateUpdate()
        {
            if (_amount > 0f) graphic.Follow(_aim.ScreenPosition);
        }

        private void OnDisable() => Apply(0f);

        private void Apply(float amount)
        {
            _amount = amount;
            SlowMotion.Set(Mathf.Lerp(1f, timeScale, amount), Mathf.Lerp(1f, soundSpeed, amount));
            volume.weight = amount;
            volume.enabled = amount > 0f;
            graphic.Show(amount);
        }
    }
}
