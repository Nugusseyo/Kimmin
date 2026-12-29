using System.Threading;
using Cysharp.Threading.Tasks;
using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>통조림. 정해진 시간 동안 체력을 조금씩 회복한다.</summary>
    [CreateAssetMenu(fileName = "CannedFood", menuName = "JYG/Item/Canned Food")]
    public class CannedFoodDataSO : InstantItemDataSO
    {
        [Header("통조림")]
        [Tooltip("모두 합쳐 회복하는 체력")]
        [SerializeField, Min(0f)] private float healAmount = 40f;
        [Tooltip("다 회복할 때까지 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float duration = 5f;
        [Tooltip("나누어 회복하는 횟수")]
        [SerializeField, Min(1)] private int healCount = 10;

        protected override float EffectDuration => duration;

        public override void Use(ItemUser user)
        {
            base.Use(user);
            HealAsync(user.Health, user.destroyCancellationToken).Forget();
        }

        // 여러 개를 이어 먹으면 저마다 따로 회복한다.
        private async UniTaskVoid HealAsync(PlayerHealth health, CancellationToken token)
        {
            for (int i = 0; i < healCount; i++)
            {
                bool isCanceled = await UniTask.WaitForSeconds(duration / healCount, cancellationToken: token)
                    .SuppressCancellationThrow();
                if (isCanceled) return;

                health.Heal(healAmount / healCount);
            }
        }
    }
}
