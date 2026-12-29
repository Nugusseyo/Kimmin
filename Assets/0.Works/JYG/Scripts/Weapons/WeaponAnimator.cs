using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 무기의 상태를 Animator에 넘기고 발사 애니메이션을 재생한다.
    /// 스왑으로 꺼지면 Animator가 초기화되고, 다시 켜질 때 꺼내는 애니메이션부터 재생된다.
    /// </summary>
    [RequireComponent(typeof(Weapon))]
    public class WeaponAnimator : MonoBehaviour
    {
        private static readonly int FireState = Animator.StringToHash("Fire");
        private static readonly int LoadedParam = Animator.StringToHash("Loaded");
        private static readonly int ReloadingParam = Animator.StringToHash("Reloading");
        private static readonly int ReloadSpeedParam = Animator.StringToHash("ReloadSpeed");
        private static readonly int FireSpeedParam = Animator.StringToHash("FireSpeed");

        [SerializeField] private Animator animator;
        [Tooltip("장전 시간에 맞춰 재생 속도를 정할 때 쓴다")]
        [SerializeField] private AnimationClip reloadClip;
        [Tooltip("발사 간격에 맞춰 재생 속도를 정할 때 쓴다")]
        [SerializeField] private AnimationClip fireClip;

        private Weapon _weapon;

        /// <summary>발사 동작의 재생 속도. 다음 발이 나가기 전에 동작이 끝나야 연사할 때도 한 발씩 쏘는 것처럼 보인다.</summary>
        public float FireSpeed => Mathf.Max(1f, fireClip.length / _weapon.FireInterval);

        private void Awake()
        {
            _weapon = GetComponent<Weapon>();
        }

        // 스왑하면 Animator의 파라미터도 초기화되므로, 바뀔 때만이 아니라 매 프레임 현재 상태를 넘긴다.
        private void Update()
        {
            animator.SetBool(LoadedParam, _weapon.CurrentAmmo > 0);
            animator.SetBool(ReloadingParam, _weapon.IsReloading);
            animator.SetFloat(ReloadSpeedParam, reloadClip.length / Mathf.Max(0.01f, _weapon.ReloadTime));
            animator.SetFloat(FireSpeedParam, FireSpeed);
        }

        public void PlayFire()
        {
            // 들고 있지 않은 무기는 꺼져 있어서 재생할 수 없다.
            if (!animator.isActiveAndEnabled) return;

            animator.CrossFadeInFixedTime(FireState, 0.03f, 0, 0f);
        }
    }
}
