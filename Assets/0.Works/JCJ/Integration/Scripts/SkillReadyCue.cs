using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>스킬 게이지가 가득 찼을 때 눈에 띄게 알린다. 막대 길이와 글자는 JYG의 SkillGaugeHUD가 맡는다.</summary>
    public sealed class SkillReadyCue : MonoBehaviour
    {
        [SerializeField] private SkillGauge gauge;
        [Tooltip("가득 찬 동안에만 켜지는 그림")]
        [SerializeField] private GameObject ready;
        [Tooltip("가득 찬 동안 두근거리는 키 안내")]
        [SerializeField] private RectTransform key;
        [SerializeField, Min(0)] private float beatsPerSecond = 1.6f;
        [SerializeField, Min(0)] private float beatSize = 0.18f;

        private void OnEnable()
        {
            gauge.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => gauge.Changed -= Refresh;

        private void Refresh()
        {
            ready.SetActive(gauge.Ratio >= 1f);
            if (!ready.activeSelf) key.localScale = Vector3.one;
        }

        private void Update()
        {
            if (!ready.activeSelf) return;
            var beat = Mathf.Abs(Mathf.Sin(Time.time * beatsPerSecond * Mathf.PI));
            key.localScale = Vector3.one * (1f + beatSize * beat);
        }
    }
}
