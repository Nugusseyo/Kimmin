using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 플레이어가 맞으면 화면 가장자리를 아픈 만큼 붉게 번쩍이고, 체력이 적은 동안에는 은은하게 남겨 둔다.
    /// 옅어질수록 화면 밖으로 물러나 적을 가리지 않는다.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public sealed class HurtFlash : MonoBehaviour
    {
        // 완전히 옅어졌을 때 테두리가 커지는 정도.
        private const float Recede = 0.18f;

        [SerializeField] private PlayerHealth player;
        [Tooltip("살짝 맞았을 때의 진하기")]
        [SerializeField, Range(0, 1)] private float lightAlpha = 0.35f;
        [Tooltip("크게 맞았을 때의 진하기")]
        [SerializeField, Range(0, 1)] private float flashAlpha = 0.85f;
        [Tooltip("한 번에 체력을 이 비율만큼 잃으면 크게 맞은 것이다")]
        [SerializeField, Range(0.01f, 1)] private float heavyRatio = 0.25f;
        [Tooltip("번쩍임이 완전히 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float fadeTime = 0.5f;
        [Tooltip("체력이 이 비율 이하면 붉은 기가 남는다. HUD의 체력이 붉어지는 비율과 같게 둔다")]
        [SerializeField, Range(0, 1)] private float lowRatio = 0.3f;
        [SerializeField, Range(0, 1)] private float lowAlpha = 0.4f;

        private Canvas canvas;
        private CanvasGroup group;
        private float alpha;
        private float lastHealth;

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            group = GetComponent<CanvasGroup>();
        }

        private void Start() => lastHealth = player.Current;
        private void OnEnable() => player.Changed += OnHealthChanged;
        private void OnDisable() => player.Changed -= OnHealthChanged;

        // 회복이 생겨도 붉게 번쩍이지 않게 줄었을 때만 반응한다.
        private void OnHealthChanged()
        {
            var lost = (lastHealth - player.Current) / player.Max;
            lastHealth = player.Current;
            if (lost > 0f) alpha = Mathf.Max(alpha, Mathf.Lerp(lightAlpha, flashAlpha, lost / heavyRatio));
        }

        // 맞자마자 상점을 열어도 붉은 채로 굳지 않게 멈추지 않는 시간을 쓴다.
        private void Update()
        {
            alpha = Mathf.MoveTowards(alpha, RestAlpha(), flashAlpha * Time.unscaledDeltaTime / fadeTime);
            group.alpha = alpha;
            transform.localScale = Vector3.one * (1f + Recede * (1f - alpha / flashAlpha));
            canvas.enabled = alpha > 0f;
        }

        private float RestAlpha()
        {
            if (player.Ratio > lowRatio) return 0f;
            return lowAlpha * (0.8f + 0.2f * Mathf.Sin(Time.time * 4f));
        }
    }
}
