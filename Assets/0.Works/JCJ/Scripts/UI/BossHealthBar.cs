using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>화면 위쪽에 고정된 보스 체력바.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthBarGraphic), typeof(CanvasGroup))]
    public sealed class BossHealthBar : MonoBehaviour
    {
        [SerializeField] internal Text nameText;
        [SerializeField] internal Text percentText;
        [Header("1080p 기준 픽셀")]
        [SerializeField] private Vector2 size = new Vector2(820f, 20f);
        [SerializeField, Min(0)] private float topMargin = 84f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.4f;
        [Tooltip("등장할 때 체력바가 0에서 차오르는 시간. 실제 체력과는 무관하다")]
        [SerializeField, Min(0.01f)] private float fillTime = 1.2f;

        private HealthBarGraphic graphic;
        private CanvasGroup group;
        private Enemy boss;
        private float ratio;
        private float fill;
        private int shownPercent = -1;

        internal bool HasBoss => boss;

        internal void Bind(Enemy target)
        {
            boss = target;
            ratio = 1f;
            shownPercent = -1;
            nameText.text = target.Data.DisplayName;
            fill = 0f;
            graphic.ResetTo(0f);
        }

        internal void Tick(Camera view, float resolution, float deltaTime)
        {
            if (boss && boss.IsAlive) ratio = boss.Health.Ratio;
            else if (boss)
            {
                if (!boss.Health.IsAlive) ratio = 0f;
                boss = null;
            }

            group.alpha = Mathf.MoveTowards(group.alpha, boss ? 1f : 0f, deltaTime / fadeTime);
            if (group.alpha <= 0f) return;

            transform.position = new Vector3(view.pixelWidth * 0.5f, view.pixelHeight - topMargin * resolution, 0f);
            transform.localScale = Vector3.one * resolution;
            fill = Mathf.MoveTowards(fill, 1f, deltaTime / fillTime);
            var shown = Mathf.Min(ratio, fill);
            graphic.Tick(shown, size, deltaTime);

            // 1% 미만이 남아도 0%로 보이지 않게 올림한다.
            var percent = Mathf.CeilToInt(shown * 100f);
            if (percent == shownPercent) return;
            shownPercent = percent;
            percentText.text = $"{percent}%";
        }

        private void Awake()
        {
            graphic = GetComponent<HealthBarGraphic>();
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }
    }
}
