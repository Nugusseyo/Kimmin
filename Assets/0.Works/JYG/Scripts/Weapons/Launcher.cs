using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>발사 애니메이션에서 장전된 투사체가 총구를 떠나는 순간에 실제 투사체를 내보내는 런처.</summary>
    public class Launcher : Gun
    {
        [Tooltip("발사 후 투사체가 나갈 때까지의 시간. 발사 애니메이션에서 투사체가 총구를 떠나는 시점. 동작이 빨라지면 그만큼 일찍 나간다")]
        [SerializeField, Min(0f)] private float launchDelay = 0.17f;

        protected float LaunchDelay => launchDelay / FireAnimationSpeed;

        protected override void Shoot(AimTarget target)
        {
            ShootDelayedAsync(target, destroyCancellationToken).Forget();
        }

        // 탄약은 이미 썼으므로, 그사이 스왑해서 런처가 꺼져도 투사체는 나가야 한다. 파괴될 때만 취소한다.
        private async UniTaskVoid ShootDelayedAsync(AimTarget target, CancellationToken token)
        {
            bool isCanceled = await UniTask.WaitForSeconds(LaunchDelay, cancellationToken: token)
                .SuppressCancellationThrow();
            if (!isCanceled) base.Shoot(target);
        }
    }
}
