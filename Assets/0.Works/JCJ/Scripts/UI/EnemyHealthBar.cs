using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>적 머리 위 체력바. 맞으면 나타나고 한동안 맞지 않으면 사라진다. 정예는 금색 테두리와 글자로 구별한다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthBarGraphic), typeof(CanvasGroup))]
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField, Min(0)] private float visibleTime = 1.5f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.25f;
        [Tooltip("방금 맞은 적이 아니면 이만큼 흐려진다. 여러 적이 겹쳐도 지금 쏘는 적이 눈에 띈다")]
        [SerializeField, Range(0, 1)] private float idleAlpha = 0.25f;
        [SerializeField] internal Text eliteLabel;
        [SerializeField] private Color eliteColor = new Color(1f, 0.8f, 0.2f);
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(1)] private float height = 8f;
        [SerializeField, Min(1)] private float minWidth = 60f;
        [SerializeField, Min(1)] private float maxWidth = 150f;
        [SerializeField] private float offset = 14f;
        [Tooltip("약점이 있는 적은 조준 마커와 겹치지 않게 더 위로 올린다")]
        [SerializeField] private float weakPointOffset = 56f;

        private HealthBarGraphic graphic;
        private CanvasGroup group;
        private Enemy enemy;
        private Vector3 position;
        private float bodyWidth;
        private float headOffset;
        private float lastRatio;
        private float lastShieldRatio;
        private float timer;
        private bool isElite;

        internal void Bind(Enemy target)
        {
            if (!graphic)
            {
                graphic = GetComponent<HealthBarGraphic>();
                group = GetComponent<CanvasGroup>();
            }
            enemy = target;
            bodyWidth = target.BodyWidth;
            headOffset = target.WeakPoints.Count > 0 ? weakPointOffset
                : target.Health.HasShield ? offset + 12f : offset;
            lastRatio = target.Health.Ratio;
            lastShieldRatio = target.Health.ShieldRatio;
            timer = visibleTime;
            graphic.ResetTo(target.RatioBeforeHit, target.ShieldRatioBeforeHit);
            isElite = target.IsElite;
            graphic.frameColor = isElite ? eliteColor : Color.clear;
            graphic.enabled = eliteLabel.enabled = false;
            group.alpha = 1f;
            // 약점 마커와 데미지 숫자보다 뒤에 그린다.
            transform.SetAsFirstSibling();
        }

        /// <returns>표시가 끝나 반납해도 되면 false</returns>
        internal bool Tick(Camera view, float resolution, float deltaTime)
        {
            if (enemy && enemy.IsAlive)
            {
                position = enemy.HeadPosition;
                var ratio = enemy.Health.Ratio;
                var shieldRatio = enemy.Health.ShieldRatio;
                if (ratio < lastRatio || shieldRatio < lastShieldRatio) timer = visibleTime;
                lastRatio = ratio;
                lastShieldRatio = shieldRatio;
            }
            else
            {
                // 죽은 적은 풀에서 재사용될 수 있으므로 더 이상 참조하지 않는다.
                if (enemy)
                {
                    lastRatio = enemy.Health.IsAlive ? lastRatio : 0f;
                    lastShieldRatio = enemy.Health.IsAlive ? lastShieldRatio : 0f;
                }
                enemy = null;
                timer = Mathf.Min(timer, fadeTime);
            }

            timer -= deltaTime;
            if (timer <= 0f) return false;

            var screen = view.WorldToScreenPoint(position);
            graphic.enabled = screen.z > view.nearClipPlane;
            eliteLabel.enabled = isElite && graphic.enabled;
            if (!graphic.enabled) return true;

            var edge = view.WorldToScreenPoint(position + view.transform.right * bodyWidth);
            var width = Mathf.Clamp(Vector2.Distance(screen, edge) / resolution, minWidth, maxWidth);
            transform.position = new Vector3(screen.x, screen.y + headOffset * resolution, 0f);
            transform.localScale = Vector3.one * resolution;
            var focus = !enemy || enemy.DamagedRecently ? 1f : idleAlpha;
            group.alpha = Mathf.MoveTowards(group.alpha, focus, deltaTime * 4f);
            group.alpha = Mathf.Min(group.alpha, timer / fadeTime);
            graphic.Tick(lastRatio, lastShieldRatio, new Vector2(width, height), deltaTime);
            return true;
        }

        private void OnDisable() => enemy = null;
    }
}
