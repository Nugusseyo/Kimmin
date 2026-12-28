using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>화면 위쪽에 고정된 보스 체력바. 큰 공격을 모으는 동안에는 남은 시간을 함께 보여준다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthBarGraphic), typeof(CanvasGroup))]
    public sealed class BossHealthBar : MonoBehaviour
    {
        [SerializeField] internal Text nameText;
        [SerializeField] internal Text percentText;
        [SerializeField] internal Text statusText;
        [SerializeField] internal HealthBarGraphic castBar;
        [SerializeField] private Color normalColor = new Color(0.9f, 0.16f, 0.2f);
        [SerializeField] private Color enragedColor = new Color(1f, 0.45f, 0.05f);
        [Header("1080p 기준 픽셀")]
        [SerializeField] private Vector2 size = new Vector2(820f, 20f);
        [SerializeField] private Vector2 castSize = new Vector2(520f, 10f);
        [SerializeField, Min(0)] internal float topMargin = 84f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.4f;
        [Tooltip("등장할 때 체력바가 0에서 차오르는 시간. 실제 체력과는 무관하다")]
        [SerializeField, Min(0.01f)] private float fillTime = 1.2f;

        private HealthBarGraphic graphic;
        private CanvasGroup group;
        private Enemy boss;
        private BossController controller;
        private float ratio;
        private float fill;
        private int shownPercent = -1;

        internal bool HasBoss => boss;

        internal void Bind(Enemy target)
        {
            boss = target;
            controller = target.GetComponent<BossController>();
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
                // 처치된 보스는 풀에서 재사용될 수 있으므로 더 이상 참조하지 않는다.
                if (!boss.Health.IsAlive) ratio = 0f;
                boss = null;
                controller = null;
            }

            group.alpha = Mathf.MoveTowards(group.alpha, boss ? 1f : 0f, deltaTime / fadeTime);
            if (group.alpha <= 0f) return;

            transform.position = new Vector3(view.pixelWidth * 0.5f, view.pixelHeight - topMargin * resolution, 0f);
            transform.localScale = Vector3.one * resolution;
            fill = Mathf.MoveTowards(fill, 1f, deltaTime / fillTime);
            graphic.color = controller && controller.IsEnraged ? enragedColor : normalColor;
            graphic.Tick(Mathf.Min(ratio, fill), size, deltaTime);
            ShowPercent(Mathf.Min(ratio, fill));
            ShowStatus(deltaTime);
        }

        private void ShowPercent(float shown)
        {
            // 1% 미만이 남아도 0%로 보이지 않게 올림한다.
            var percent = Mathf.CeilToInt(shown * 100f);
            if (percent == shownPercent) return;
            shownPercent = percent;
            percentText.text = $"{percent}%";
        }

        private void ShowStatus(float deltaTime)
        {
            var cast = controller ? controller.CastRatio : 0f;
            castBar.enabled = cast > 0f;
            if (cast > 0f) castBar.Tick(cast, castSize, deltaTime);
            if (cast > 0f) statusText.text = "약점을 모두 부숴라!";
            else if (controller && controller.IsStunned) statusText.text = "저지 성공! 기절했다";
            else statusText.text = "";
        }

        private void Awake()
        {
            graphic = GetComponent<HealthBarGraphic>();
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }
    }
}
