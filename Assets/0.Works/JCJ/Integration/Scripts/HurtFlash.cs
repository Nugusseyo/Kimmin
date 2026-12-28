using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>플레이어가 맞으면 화면 가장자리를 붉게 번쩍이고, 체력이 적은 동안에는 은은하게 남겨 둔다.</summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public sealed class HurtFlash : MonoBehaviour
    {
        [SerializeField] private DefenseHealth player;
        [SerializeField, Range(0, 1)] private float flashAlpha = 0.9f;
        [Tooltip("번쩍임이 완전히 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float fadeTime = 0.5f;
        [Tooltip("체력이 이 비율 아래면 붉은 기가 남는다")]
        [SerializeField, Range(0, 1)] private float lowRatio = 0.3f;
        [SerializeField, Range(0, 1)] private float lowAlpha = 0.4f;

        private Canvas canvas;
        private CanvasGroup group;
        private float alpha;

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            group = GetComponent<CanvasGroup>();
        }

        private void OnEnable() => player.Damaged += Flash;
        private void OnDisable() => player.Damaged -= Flash;
        private void Flash() => alpha = flashAlpha;

        // 맞자마자 상점을 열어도 붉은 채로 굳지 않게 멈추지 않는 시간을 쓴다.
        private void Update()
        {
            alpha = Mathf.MoveTowards(alpha, RestAlpha(), flashAlpha * Time.unscaledDeltaTime / fadeTime);
            group.alpha = alpha;
            canvas.enabled = alpha > 0f;
        }

        private float RestAlpha()
        {
            if (player.Current >= player.Max * lowRatio) return 0f;
            return lowAlpha * (0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f));
        }
    }
}
