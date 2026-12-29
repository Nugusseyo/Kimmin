using UnityEngine;

namespace JYG.Items
{
    /// <summary>캣닢. 정해진 시간 동안 모든 무기가 훨씬 빨리 쏘고 빨리 장전한다. 총알은 평소처럼 줄어든다.</summary>
    [CreateAssetMenu(fileName = "Catnip", menuName = "JYG/Item/Catnip")]
    public class CatnipDataSO : InstantItemDataSO
    {
        [Header("캣닢")]
        [Tooltip("효과가 이어지는 시간(초). 이어지는 중에 또 쓰면 이 시간으로 되돌아간다")]
        [SerializeField, Min(0f)] private float duration = 6f;
        [Tooltip("그동안 발사 간격과 장전 시간에 곱하는 비율. 0.4면 40%만 걸린다")]
        [SerializeField, Range(0.1f, 1f)] private float timeRatio = 0.4f;

        protected override float EffectDuration => duration;

        public override void Use(ItemUser user)
        {
            base.Use(user);
            user.Weapons.Boost(timeRatio, duration);
        }
    }
}
