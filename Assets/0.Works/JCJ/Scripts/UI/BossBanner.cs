using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>보스가 나타날 때 화면을 가로지르는 경고 띠.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BossBanner : MonoBehaviour
    {
        [SerializeField] internal Text title;
        [SerializeField, Min(0.01f)] private float openTime = 0.18f;
        [SerializeField, Min(0)] private float holdTime = 1.8f;
        [SerializeField, Min(0.01f)] private float closeTime = 0.3f;
        [Tooltip("화면 아래에서부터의 높이 비율")]
        [SerializeField, Range(0, 1)] private float screenHeight = 0.27f;

        private CanvasGroup group;
        private RectTransform rect;
        private float time = float.MaxValue;

        internal void Show(string bossName)
        {
            title.text = $"{bossName} 등장";
            time = 0f;
        }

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
            title.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(40f, -40f, time / (openTime + holdTime)), 14f);
        }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            group.alpha = 0f;
        }

        private void OnDisable() => time = float.MaxValue;
    }
}
