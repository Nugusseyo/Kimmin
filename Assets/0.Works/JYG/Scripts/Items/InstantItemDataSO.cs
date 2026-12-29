using UnityEngine;

namespace JYG.Items
{
    /// <summary>누르는 즉시 효과가 나는 아이템. 효과는 자식이 Use를 override해서 구현한다.</summary>
    public abstract class InstantItemDataSO : ItemDataSO
    {
        [Tooltip("쓰는 순간 플레이어를 감싸는 파티클. 다 나오면 스스로 사라진다")]
        [SerializeField] private ParticleSystem effectPrefab;

        /// <summary>효과가 이어지는 시간(초). 파티클도 그동안 나온다. 0이면 파티클에 정해 둔 시간만큼 나온다.</summary>
        protected virtual float EffectDuration => 0f;

        /// <summary>지금 쓰면 효과가 있는지. false면 눌러도 쓰이지 않고 아이템도 줄지 않는다.</summary>
        public virtual bool CanUse(ItemUser user) => true;

        /// <summary>효과를 낸다. override하면 base를 불러야 파티클이 나온다.</summary>
        public virtual void Use(ItemUser user)
        {
            ParticleSystem effect = Instantiate(effectPrefab, user.EffectPosition, Quaternion.identity);
            if (EffectDuration <= 0f) return;

            // 나오는 시간은 멈춰 있을 때만 바꿀 수 있다.
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = effect.main;
            main.duration = EffectDuration;
            effect.Play(true);
        }
    }
}
