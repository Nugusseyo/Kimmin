using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 애니메이션이 있는 런처. 발사 애니메이션에서 장전된 투사체가 총구를 떠나는 순간에 실제 투사체를 내보낸다.
    /// 스왑으로 꺼지면 Animator가 초기화되고, 다시 켜질 때 꺼내는 애니메이션부터 재생된다.
    /// </summary>
    public class Launcher : Gun
    {
        private static readonly int FireState = Animator.StringToHash("Fire");
        private static readonly int LoadedParam = Animator.StringToHash("Loaded");
        private static readonly int ReloadingParam = Animator.StringToHash("Reloading");
        private static readonly int ReloadSpeedParam = Animator.StringToHash("ReloadSpeed");

        [SerializeField] private Animator animator;
        [Tooltip("장전 시간에 맞춰 재생 속도를 정할 때 쓴다")]
        [SerializeField] private AnimationClip reloadClip;
        [Tooltip("발사 후 투사체가 나갈 때까지의 시간. 발사 애니메이션에서 투사체가 총구를 떠나는 시점")]
        [SerializeField, Min(0f)] private float launchDelay = 0.17f;

        // 스왑하면 Animator의 파라미터도 초기화되므로, 바뀔 때만이 아니라 매 프레임 현재 상태를 넘긴다.
        private void Update()
        {
            animator.SetBool(LoadedParam, CurrentAmmo > 0);
            animator.SetBool(ReloadingParam, IsReloading);
            animator.SetFloat(ReloadSpeedParam, reloadClip.length / Mathf.Max(0.01f, ReloadTime));
        }

        protected override void Shoot(AimTarget target)
        {
            animator.CrossFadeInFixedTime(FireState, 0.03f, 0, 0f);
            ShootDelayedAsync(target, destroyCancellationToken).Forget();
        }

        // 탄약은 이미 썼으므로, 그사이 스왑해서 런처가 꺼져도 투사체는 나가야 한다. 파괴될 때만 취소한다.
        private async UniTaskVoid ShootDelayedAsync(AimTarget target, CancellationToken token)
        {
            bool isCanceled = await UniTask.WaitForSeconds(launchDelay, cancellationToken: token)
                .SuppressCancellationThrow();
            if (!isCanceled) base.Shoot(target);
        }
    }
}
