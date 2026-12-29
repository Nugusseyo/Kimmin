using System;
using UnityEngine;

namespace JYG.Weapons
{
    public class SkillGauge : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxGauge = 100f;

        public event Action Changed;

        public float Current { get; private set; }
        public float Ratio => Current / maxGauge;

        /// <summary>게이지를 채운다. 총이 적중하면 Player가 호출한다.</summary>
        public void Add(float amount)
        {
            Current = Mathf.Clamp(Current + amount, 0f, maxGauge);
            Changed?.Invoke();
        }

        /// <summary>가득 찬 게이지의 ratio(0~1)만큼을 채운다.</summary>
        public void Restore(float ratio) => Add(maxGauge * ratio);

        /// <summary>가득 찬 게이지의 ratio(0~1)만큼을 소모한다. 모자라면 0까지만 줄어든다.</summary>
        public void Consume(float ratio)
        {
            Current = ratio >= Ratio ? 0f : Current - maxGauge * ratio;
            Changed?.Invoke();
        }

        /// <summary>게이지를 모두 소모하고, 소모하기 전의 비율(0~1)을 돌려준다.</summary>
        public float ConsumeAll()
        {
            float ratio = Ratio;
            Consume(ratio);
            return ratio;
        }
    }
}
