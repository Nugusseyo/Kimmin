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
        [Tooltip("화면 위에서 막대까지. 이름이 전투 HUD(위 145픽셀) 바로 아래에 오고, 막대는 보스 얼굴 위에서 끝난다")]
        [SerializeField, Min(0)] internal float top = 204f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.4f;
        [Tooltip("등장할 때 체력바가 0에서 차오르는 시간. 실제 체력과는 무관하다")]
        [SerializeField, Min(0.01f)] private float fillTime = 1.2f;

        private static readonly string[] DazedLines = { "#$#@", "@#$%", "#@!$", "%$#@", "!#*$", "@!$#" };
        private HealthBarGraphic graphic;
        private CanvasGroup group;
        private Enemy boss;
        private BossController controller;
        private float ratio;
        private float fill;
        private float dazedTime;
        private int shownPercent = -1;
        private int dazedIndex;
        private int baseFontSize;
        private FontStyle baseFontStyle;
        private Quaternion baseStatusRotation;

        internal bool HasBoss => boss;
        internal bool HasLivingBoss => boss && boss.IsAlive;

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

        internal void Unbind()
        {
            boss = null;
            controller = null;
        }

        internal void Tick(Camera view, float deltaTime)
        {
            if (boss && boss.IsAlive) ratio = boss.Health.Ratio;
            else if (boss)
            {
                // 처치된 보스는 풀에서 재사용될 수 있으므로 더 이상 참조하지 않는다.
                if (boss.State != EnemyState.Retreating) ratio = 0f;
                Unbind();
            }

            group.alpha = Mathf.MoveTowards(group.alpha, boss ? 1f : 0f, deltaTime / fadeTime);
            if (group.alpha <= 0f) return;

            var scale = HudScale.Fixed(view);
            transform.position = new Vector3(view.pixelWidth * 0.5f, view.pixelHeight - top * scale, 0f);
            transform.localScale = Vector3.one * scale;
            fill = Mathf.MoveTowards(fill, 1f, deltaTime / fillTime);
            graphic.color = controller && controller.IsEnraged ? enragedColor : normalColor;
            graphic.Tick(Mathf.Min(ratio, fill), size, deltaTime);
            ShowPercent();
            ShowStatus(deltaTime);
        }

        private void ShowPercent()
        {
            // 1% 미만이 남아도 0%로 보이지 않게 올림한다.
            var percent = Mathf.CeilToInt(ratio * 100f);
            if (percent == shownPercent) return;
            shownPercent = percent;
            percentText.text = $"{percent}%";
        }

        private void ShowStatus(float deltaTime)
        {
            var cast = controller ? controller.CastRatio : 0f;
            castBar.enabled = cast > 0f;
            if (cast > 0f) castBar.Tick(cast, castSize, deltaTime);

            var loud = controller && controller.CurrentPattern is BarragePattern barrage && barrage.loud
                       && controller.Warning.Length > 0;
            statusText.fontStyle = loud ? FontStyle.Bold : baseFontStyle;
            statusText.fontSize = loud ? baseFontSize + 28 : baseFontSize;

            if (controller && controller.IsStunned)
            {
                dazedTime += deltaTime;
                if (dazedTime >= 0.16f)
                {
                    dazedTime = 0f;
                    dazedIndex = (dazedIndex + 1) % DazedLines.Length;
                }
                statusText.text = DazedLines[dazedIndex];
                statusText.rectTransform.localRotation =
                    Quaternion.Euler(0f, 0f, 10f * Mathf.Sin(Time.unscaledTime * 11f));
                return;
            }

            dazedTime = 0f;
            statusText.rectTransform.localRotation = baseStatusRotation;
            if (controller && controller.Warning.Length > 0) statusText.text = controller.Warning;
            else statusText.text = "";
        }

        private void Awake()
        {
            graphic = GetComponent<HealthBarGraphic>();
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            baseFontSize = statusText.fontSize;
            baseFontStyle = statusText.fontStyle;
            baseStatusRotation = statusText.rectTransform.localRotation;
        }
    }
}
