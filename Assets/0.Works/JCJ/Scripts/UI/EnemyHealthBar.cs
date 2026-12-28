using UnityEngine;

namespace JCJ
{
    /// <summary>적 머리 위 체력바. 맞으면 나타나고 한동안 맞지 않으면 사라진다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthBarGraphic), typeof(CanvasGroup))]
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField, Min(0)] private float visibleTime = 3f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.25f;
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(1)] private float height = 8f;
        [SerializeField, Min(1)] private float minWidth = 60f;
        [SerializeField, Min(1)] private float maxWidth = 150f;
        [SerializeField] private float offset = 14f;

        private HealthBarGraphic graphic;
        private CanvasGroup group;
        private Enemy enemy;
        private Vector3 position;
        private float bodyWidth;
        private float lastRatio;
        private float timer;

        internal void Bind(Enemy target)
        {
            if (!graphic)
            {
                graphic = GetComponent<HealthBarGraphic>();
                group = GetComponent<CanvasGroup>();
            }
            enemy = target;
            bodyWidth = target.BodyWidth;
            lastRatio = target.Health.Ratio;
            timer = visibleTime;
            graphic.ResetTo(target.RatioBeforeHit);
            graphic.enabled = false;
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
                if (ratio < lastRatio) timer = visibleTime;
                lastRatio = ratio;
            }
            else
            {
                // 죽은 적은 풀에서 재사용될 수 있으므로 더 이상 참조하지 않는다.
                if (enemy) lastRatio = enemy.Health.IsAlive ? lastRatio : 0f;
                enemy = null;
                timer = Mathf.Min(timer, fadeTime);
            }

            timer -= deltaTime;
            if (timer <= 0f) return false;

            var screen = view.WorldToScreenPoint(position);
            graphic.enabled = screen.z > view.nearClipPlane;
            if (!graphic.enabled) return true;

            var edge = view.WorldToScreenPoint(position + view.transform.right * bodyWidth);
            var width = Mathf.Clamp(Vector2.Distance(screen, edge) / resolution, minWidth, maxWidth);
            transform.position = new Vector3(screen.x, screen.y + offset * resolution, 0f);
            transform.localScale = Vector3.one * resolution;
            group.alpha = Mathf.Clamp01(timer / fadeTime);
            graphic.Tick(lastRatio, new Vector2(width, height), deltaTime);
            return true;
        }

        private void OnDisable() => enemy = null;
    }
}
