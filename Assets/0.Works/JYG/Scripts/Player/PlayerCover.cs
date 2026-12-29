using System;
using JCJ.Integration;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 엄폐. 숨는 동안 바리케이드 뒤로 몸을 낮추고, 플레이어가 받을 피해를 바리케이드가 대신 받는다. 그동안에는 쏠 수 없다.
    /// 바리케이드가 없거나 무너졌으면 숨을 수 없고, 숨어 있는 사이에 무너지면 저절로 일어난다.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth), typeof(WeaponController), typeof(WeaponAim))]
    public class PlayerCover : MonoBehaviour
    {
        // 몸을 이만큼 일으킨 다음부터 쏠 수 있다. 다 일어날 때까지 기다리면 답답하다.
        private const float FireAmount = 0.35f;

        [Tooltip("몸을 숨길 바리케이드. 비워 두면 숨을 수 없다")]
        [SerializeField] private BarricadeView barricade;
        [Tooltip("적이 노리는 위치. 숨는 동안 앞을 막은 상자로 옮겨서, 날아오는 것이 상자에 맞게 한다")]
        [SerializeField] private Transform aimPoint;

        [Header("움직임")]
        [Tooltip("다 숨거나 다 일어나는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float moveTime = 0.18f;
        [Tooltip("숨었을 때 총이 놓이는 자리. 앞을 막은 상자의 바닥 가운데가 기준이다. 캐릭터는 이 총 뒤에 선다")]
        [SerializeField] private Vector3 gunPosition = new(0.38f, 0.35f, -1.15f);
        [Tooltip("숨는 동안 적이 노리는 높이(m). 앞을 막은 상자의 바닥이 기준이다")]
        [SerializeField, Min(0f)] private float hitHeight = 0.5f;

        private PlayerHealth _health;
        private WeaponController _weapons;
        private WeaponAim _aim;
        private BarricadeHealth _barricadeHealth;
        private Vector3 _aimPointPosition;
        private Vector3 _shelter;
        private float _progress;

        /// <summary>숨을 바리케이드가 없는데 숨으려고 한 순간 발생한다.</summary>
        public event Action Denied;

        /// <summary>숨어 있는지. 숨기 시작한 순간부터 바리케이드가 피해를 대신 받는다.</summary>
        public bool IsHiding { get; private set; }
        /// <summary>몸을 숨긴 정도. 0이면 선 자세, 1이면 다 숨은 자세.</summary>
        public float Amount => Mathf.SmoothStep(0f, 1f, _progress);
        /// <summary>지금 숨을 수 있는지. 서 있는 바리케이드가 있어야 한다.</summary>
        public bool CanHide => _barricadeHealth != null && _barricadeHealth.IsAlive && _health.IsAlive;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _weapons = GetComponent<WeaponController>();
            _aim = GetComponent<WeaponAim>();
            if (barricade != null) _barricadeHealth = barricade.GetComponent<BarricadeHealth>();
            _aimPointPosition = aimPoint.position;
        }

        /// <summary>몸을 숨긴다. 숨을 바리케이드가 없으면 숨지 않고 Denied를 알린다.</summary>
        public void Hide()
        {
            if (IsHiding) return;

            if (!CanHide)
            {
                Denied?.Invoke();
                return;
            }

            IsHiding = true;
            _health.Shelter = _barricadeHealth;
            _weapons.SetLowered(true);
        }

        /// <summary>숨기를 그만두고 일어난다.</summary>
        public void StandUp()
        {
            IsHiding = false;
            _health.Shelter = null;
        }

        private void Update()
        {
            if (IsHiding && !CanHide) StandUp();
            // 숨어 있던 상자가 부서지면 아직 서 있는 옆 상자로 옮겨 간다.
            if (IsHiding) UpdateShelter();

            _progress = Mathf.MoveTowards(_progress, IsHiding ? 1f : 0f, Time.deltaTime / moveTime);
            ApplyPose();
        }

        private void UpdateShelter()
        {
            Vector3 shelter = barricade.GetShelter(_aimPointPosition);
            _shelter = _progress > 0f
                ? Vector3.MoveTowards(_shelter, shelter, Vector3.Distance(_shelter, shelter) * Time.deltaTime / moveTime + Time.deltaTime)
                : shelter;
        }

        private void ApplyPose()
        {
            _weapons.SetLowered(IsHiding || Amount > FireAmount);
            _aim.Shift(_shelter + transform.rotation * gunPosition, Amount);
            aimPoint.position = Vector3.Lerp(_aimPointPosition, _shelter + Vector3.up * hitHeight, Amount);
        }
    }
}
