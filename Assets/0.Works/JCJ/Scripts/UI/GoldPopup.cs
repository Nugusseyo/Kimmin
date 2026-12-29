using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>처치한 적의 머리 위에 잠깐 떠 있다가 골드 표기로 빨려 들어가는 골드.</summary>
    [DisallowMultipleComponent]
    public sealed class GoldPopup : MonoBehaviour
    {
        [Tooltip("묶음의 한가운데에 둔다. 날아갈 때 이 그림이 골드 표기에 겹친다")]
        [SerializeField] internal Graphic icon;
        [SerializeField] internal Text amount;
        [SerializeField] internal CanvasGroup group;
        [SerializeField, Min(0.01f)] private float popTime = 0.15f;
        [Tooltip("날아가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float flyTime = 0.45f;
        [Tooltip("골드 표기에 닿을 때의 크기")]
        [SerializeField, Min(0)] private float landSize = 0.8f;
        [SerializeField, Min(1)] private float eliteSize = 1.5f;
        [SerializeField, Min(1)] private float bossSize = 2.2f;
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(0)] private float startHeight = 24f;
        [SerializeField, Min(0)] private float rise = 36f;
        [Tooltip("아이콘과 숫자를 합쳐 머리 가운데에 오도록 왼쪽으로 옮기는 거리")]
        [SerializeField, Min(0)] private float centering = 26f;

        private Vector3 position;
        private Vector2 launchPoint;
        private float size;
        private float wait;
        private float age;

        internal float Size => size;
        internal int Gold { get; private set; }

        /// <param name="launchDelay">날아가기 전까지 머리 위에 떠 있는 시간(초)</param>
        internal void Show(in EnemyKilledInfo info, float launchDelay)
        {
            var isBoss = info.Data.IsBoss;
            size = isBoss ? bossSize : info.IsElite ? eliteSize : 1f;
            // 보스는 머리가 화면 맨 위라 몸 가운데에서 띄워야 보인다.
            position = isBoss ? Vector3.Lerp(info.Position, info.HeadPosition, 0.4f) : info.HeadPosition;
            Gold = info.Gold;
            amount.text = $"+{info.Gold}";
            wait = launchDelay;
            age = 0f;
            group.alpha = 0f;
            SetAmountAlpha(1f);
        }

        /// <param name="wallet">골드 표기의 화면 위치. 없으면 제자리에서 옅어진다</param>
        /// <returns>표시가 끝나 반납해도 되면 false</returns>
        internal bool Tick(Camera view, float resolution, Vector2? wallet, float deltaTime)
        {
            age += deltaTime;
            if (age >= wait + flyTime) return false;

            if (age < wait) Float(view, resolution);
            else Fly((age - wait) / flyTime, resolution, wallet);
            return true;
        }

        private void Float(Camera view, float resolution)
        {
            var screen = view.WorldToScreenPoint(position);
            group.alpha = screen.z > view.nearClipPlane ? 1f : 0f;
            var left = 1f - age / wait;
            launchPoint = new Vector2(screen.x - centering * size * resolution,
                screen.y + (startHeight + rise * (1f - left * left)) * resolution);
            transform.position = launchPoint;
            var pop = Mathf.Sin(Mathf.Clamp01(age / popTime) * Mathf.PI) * 0.4f;
            transform.localScale = Vector3.one * (size * (1f + pop) * resolution);
        }

        // 살짝 아래로 처졌다가 점점 빨라지며 빨려 들어간다.
        private void Fly(float progress, float resolution, Vector2? wallet)
        {
            SetAmountAlpha(Mathf.Clamp01(1f - progress * 3f));
            if (!wallet.HasValue)
            {
                group.alpha = Mathf.Min(group.alpha, 1f - progress);
                return;
            }
            var end = wallet.Value;
            var bend = new Vector2(Mathf.LerpUnclamped(launchPoint.x, end.x, 0.25f),
                Mathf.LerpUnclamped(launchPoint.y, end.y, -0.2f));
            var along = progress * progress;
            transform.position = Vector2.Lerp(Vector2.Lerp(launchPoint, bend, along), Vector2.Lerp(bend, end, along), along);
            transform.localScale = Vector3.one * (Mathf.Lerp(size, landSize, along) * resolution);
        }

        private void SetAmountAlpha(float alpha)
        {
            var color = amount.color;
            color.a = alpha;
            amount.color = color;
        }
    }
}
