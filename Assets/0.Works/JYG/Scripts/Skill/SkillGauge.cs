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

        /// <summary>게이지를 채운다. 나중에 총이 적중했을 때 이 함수를 호출하면 된다.</summary>
        public void Add(float amount)
        {
            Current = Mathf.Clamp(Current + amount, 0f, maxGauge);
            Changed?.Invoke();
        }

        /// <summary>게이지를 모두 소모하고, 소모하기 전의 비율(0~1)을 돌려준다.</summary>
        public float ConsumeAll()
        {
            float ratio = Ratio;
            Current = 0f;
            Changed?.Invoke();
            return ratio;
        }
    }
}
