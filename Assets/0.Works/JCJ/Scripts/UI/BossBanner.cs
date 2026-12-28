using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>보스 등장 경고, 분노, 처치를 알리며 화면을 가로지르는 띠.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BossBanner : MonoBehaviour
    {
        [SerializeField] internal Text title;
        [SerializeField] internal Text subtitle;
        [SerializeField] internal Graphic back;
        [SerializeField] private Color warningColor = new Color(0.72f, 0.05f, 0.08f, 0.82f);
        [SerializeField] private Color victoryColor = new Color(0.1f, 0.42f, 0.62f, 0.82f);
        [SerializeField, Min(0.01f)] private float openTime = 0.18f;
        [SerializeField, Min(0.01f)] private float closeTime = 0.3f;
        [Tooltip("화면 아래에서부터의 높이 비율. 전투 구역을 가리지 않는 위쪽이 좋다")]
        [SerializeField, Range(0, 1)] private float screenHeight = 0.73f;

        private CanvasGroup group;
        private RectTransform rect;
        private float holdTime;
        private float time = float.MaxValue;

        internal void Tick(Camera view, float resolution, float deltaTime)
        {
            var closing = time - openTime - holdTime;
            if (closing >= closeTime)
            {
                group.alpha = 0f;
                return;
            }

            time += deltaTime;
            group.alpha = 1f - Mathf.Clamp01(closing / closeTime);
            transform.position = new Vector3(view.pixelWidth * 0.5f, view.pixelHeight * screenHeight, 0f);
            transform.localScale = new Vector3(resolution, resolution * Mathf.Clamp01(time / openTime), 1f);
            rect.sizeDelta = new Vector2(view.pixelWidth / resolution, rect.sizeDelta.y);
            // 글자가 천천히 흘러가 멈춘 화면처럼 보이지 않게 한다.
            var position = title.rectTransform.anchoredPosition;
            position.x = Mathf.Lerp(40f, -40f, time / (openTime + holdTime));
            title.rectTransform.anchoredPosition = position;
        }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            group.alpha = 0f;
        }

        private void OnEnable()
        {
            EnemyEvents.BossMoment += OnBossMoment;
            EnemyEvents.Killed += OnKilled;
        }

        private void OnDisable()
        {
            EnemyEvents.BossMoment -= OnBossMoment;
            EnemyEvents.Killed -= OnKilled;
            time = float.MaxValue;
        }

        private void OnBossMoment(BossMomentInfo info)
        {
            var boss = info.Data.DisplayName;
            if (info.Moment == BossMoment.Incoming)
                Show($"경고! {boss} 접근", "퍼리 반대! 퍼리 반대! 퍼리 반대!", 2.8f, warningColor);
            else if (info.Moment == BossMoment.Enraged)
                Show($"{boss} 분노", "공격이 빨라집니다", 1.4f, warningColor);
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            if (info.Data.IsBoss) Show($"{info.Data.DisplayName} 격파!", $"골드 +{info.Gold}", 2.2f, victoryColor);
        }

        private void Show(string message, string detail, float hold, Color color)
        {
            title.text = message;
            subtitle.text = detail;
            back.color = color;
            holdTime = hold;
            time = 0f;
        }
    }
}
