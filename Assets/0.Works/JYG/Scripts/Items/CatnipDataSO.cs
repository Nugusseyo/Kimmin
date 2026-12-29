using UnityEngine;

namespace JYG.Items
{
    /// <summary>캣닢. 정해진 시간 동안 모든 무기의 발사 간격을 없앤다. 총알은 평소처럼 줄어든다.</summary>
    [CreateAssetMenu(fileName = "Catnip", menuName = "JYG/Item/Catnip")]
    public class CatnipDataSO : InstantItemDataSO
    {
        [Header("캣닢")]
        [Tooltip("효과가 이어지는 시간(초). 이어지는 중에 또 쓰면 이 시간으로 되돌아간다")]
        [SerializeField, Min(0f)] private float duration = 4f;
        [Tooltip("그동안의 발사 간격(초). 화면이 부드러운 컴퓨터에서 더 빨리 쏘지 않도록, 간격을 아주 없애지 않고 짧게 남긴다")]
        [SerializeField, Min(0f)] private float fireInterval = 0.05f;

        protected override float EffectDuration => duration;

        public override void Use(ItemUser user)
        {
            base.Use(user);
            user.Weapons.BoostFireRate(fireInterval, duration);
        }
    }
}
