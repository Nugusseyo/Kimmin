using UnityEngine;

namespace JYG.Items
{
    /// <summary>동물 병원 주사기. 체력을 한꺼번에 많이 회복하는 대신 최대 체력이 줄어든다.</summary>
    [CreateAssetMenu(fileName = "Syringe", menuName = "JYG/Item/Syringe")]
    public class SyringeDataSO : InstantItemDataSO
    {
        [Header("주사기")]
        [Tooltip("즉시 회복하는 체력")]
        [SerializeField, Min(0f)] private float healAmount = 80f;
        [Tooltip("줄어드는 최대 체력. 되돌아오지 않는다")]
        [SerializeField, Min(0f)] private float maxHealthLoss = 10f;

        // 줄어든 최대 체력보다 지금 체력이 많으면, 맞았을 때 오히려 체력이 줄어든다.
        public override bool CanUse(ItemUser user) => user.Health.Current < user.Health.Max - maxHealthLoss;

        public override void Use(ItemUser user)
        {
            base.Use(user);
            user.Health.DecreaseMax(maxHealthLoss);
            user.Health.Heal(healAmount);
        }
    }
}
