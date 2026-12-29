using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>처치한 적의 머리 위로 떠오르는 골드.</summary>
    [DisallowMultipleComponent]
    public sealed class GoldPopup : MonoBehaviour
    {
        [SerializeField] internal Text amount;
        [SerializeField] internal CanvasGroup group;
        [SerializeField, Min(0.1f)] private float duration = 1.1f;
        [SerializeField, Min(0.01f)] private float popTime = 0.15f;
        [SerializeField, Min(1)] private float eliteSize = 1.5f;
        [SerializeField, Min(1)] private float bossSize = 2.2f;
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(0)] private float startHeight = 24f;
        [SerializeField, Min(0)] private float rise = 80f;

        private Vector3 position;
        private float size;
        private float age;

        internal float Size => size;

        internal void Show(in EnemyKilledInfo info)
        {
            var isBoss = info.Data.IsBoss;
            size = isBoss ? bossSize : info.IsElite ? eliteSize : 1f;
            // 보스는 머리가 화면 맨 위라 몸 가운데에서 띄워야 보인다.
            position = isBoss ? Vector3.Lerp(info.Position, info.HeadPosition, 0.4f) : info.HeadPosition;
            amount.text = $"골드 +{info.Gold}";
            age = 0f;
            group.alpha = 0f;
        }

        /// <returns>표시가 끝나 반납해도 되면 false</returns>
        internal bool Tick(Camera view, float resolution, float deltaTime)
        {
            age += deltaTime;
            if (age >= duration) return false;

            var progress = age / duration;
            var screen = view.WorldToScreenPoint(position);
            group.alpha = screen.z > view.nearClipPlane ? Mathf.Clamp01((1f - progress) * 3f) : 0f;
            var eased = 1f - (1f - progress) * (1f - progress);
            transform.position = new Vector3(screen.x, screen.y + (startHeight + rise * eased) * resolution, 0f);
            var pop = Mathf.Sin(Mathf.Clamp01(age / popTime) * Mathf.PI) * 0.4f;
            transform.localScale = Vector3.one * (size * (1f + pop) * resolution);
            return true;
        }
    }
}
