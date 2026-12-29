using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>적의 머리 위에 떠서 한마디를 보여주는 말풍선.</summary>
    [DisallowMultipleComponent]
    public sealed class SpeechBubble : MonoBehaviour
    {
        // 글자를 두 배 크기로 만들어 줄여 그려야 4K에서도 흐려지지 않는다.
        private const float TextScale = 0.5f;

        [SerializeField] internal Text line;
        [SerializeField] internal BubbleGraphic back;
        [SerializeField] internal CanvasGroup group;
        [SerializeField, Min(0.5f)] private float duration = 2.2f;
        [SerializeField, Min(0.5f)] private float bossDuration = 3.2f;
        [SerializeField, Min(0.01f)] private float popTime = 0.14f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.2f;
        [Tooltip("조준점이 말풍선 위에 오면 뒤의 적이 보이도록 이만큼 흐려진다")]
        [SerializeField, Range(0, 1)] private float aimedAlpha = 0.25f;
        [Tooltip("보스의 말은 조준점이 겹쳐도 읽을 수 있어야 한다")]
        [SerializeField, Range(0, 1)] private float bossAimedAlpha = 0.65f;
        [Header("1080p 기준 픽셀")]
        [SerializeField] private Vector2 padding = new Vector2(20f, 11f);
        [SerializeField, Min(0)] private float tail = 22f;
        [Tooltip("머리 위로 띄우는 높이")]
        [SerializeField, Min(0)] private float lift = 34f;
        [Tooltip("약점 마커와 체력바를 피해야 하는 적을 띄우는 높이")]
        [SerializeField, Min(0)] private float weakPointLift = 80f;
        [SerializeField, Min(1)] private float bossSize = 1.35f;
        [Tooltip("정예는 체력바 위의 글자를 피해 이만큼 더 띄운다")]
        [SerializeField, Min(0)] private float eliteLift = 24f;
        [Tooltip("쓰러지며 남기는 말은 떠오르는 골드를 피해 머리 옆에 띄운다. 머리에서 떨어진 거리")]
        [SerializeField, Min(0)] private float side = 20f;
        [Tooltip("보스의 말은 얼굴을 가리지 않게 늘 옆에 띄운다. 얼굴에서 떨어진 거리")]
        [SerializeField, Min(0)] private float bossSide = 60f;
        [Tooltip("보스의 머리 꼭대기에서 입까지(m)")]
        [SerializeField, Min(0)] private float bossMouth = 1.5f;
        [Tooltip("보스 체력바와 띠를 가리지 않도록 이보다 위로는 올라가지 않는다")]
        [SerializeField, Min(0)] private float topLimit = 255f;

        private Vector3 position;
        private Vector2 offset;
        private float life;
        private float age;
        private bool isBoss;
        private bool lastWords;
        private bool dismissing;

        /// <summary>말하는 적. 쓰러지며 남긴 말이면 비어 있다.</summary>
        internal Enemy Speaker { get; private set; }
        internal Vector3 Position => position;

        internal void Shout(Enemy speaker, string text)
        {
            Speaker = speaker;
            lastWords = false;
            var above = speaker.WeakPoints.Count > 0 ? weakPointLift : lift;
            if (speaker.IsElite) above += eliteLift;
            Begin(speaker.Data, speaker.HeadPosition, text, new Vector2(0f, above));
        }

        internal void SayLastWords(in EnemyKilledInfo info, string text)
        {
            Speaker = null;
            lastWords = true;
            Begin(info.Data, info.HeadPosition, text, new Vector2(side, 0f));
        }

        /// <returns>말이 끝나 반납해도 되면 false</returns>
        internal bool Tick(Camera view, Vector2 aimPoint, float deltaTime)
        {
            if (Speaker)
            {
                if (!Speaker.IsAlive) return false;
                position = Speaker.HeadPosition;
            }
            age += deltaTime;
            if (age >= life) return false;

            var head = view.WorldToScreenPoint(isBoss ? position + Vector3.down * bossMouth : position);
            if (head.z <= view.nearClipPlane)
            {
                group.alpha = 0f;
                return true;
            }

            var scale = HudScale.Follow(view) * (isBoss ? bossSize : 1f);
            var half = back.Size * (0.5f * scale);
            var tip = (Vector2)head + offset * scale;
            var center = tip + (offset.x > 0f
                ? new Vector2(half.x + tail * scale, 0f)
                : new Vector2(0f, half.y + tail * scale));
            center.x = Mathf.Clamp(center.x, half.x, view.pixelWidth - half.x);
            center.y = Mathf.Min(center.y, view.pixelHeight - topLimit * HudScale.Fixed(view) - half.y);

            transform.position = center;
            var pop = Mathf.Clamp01(age / popTime);
            transform.localScale = Vector3.one * (scale * Mathf.Lerp(0.5f, 1f, pop * (2f - pop)));
            back.PointTo((tip - center) / scale, tail);

            var aim = aimPoint - center;
            var isAimed = Mathf.Abs(aim.x) < half.x && Mathf.Abs(aim.y) < half.y;
            // 쓰러지며 남긴 말은 조준점을 가리면 바로 흐려져 사라진다.
            if (lastWords && isAimed) dismissing = true;
            if (dismissing)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, deltaTime / fadeTime);
                return group.alpha > 0f;
            }

            var alpha = !isAimed ? 1f : isBoss ? bossAimedAlpha : aimedAlpha;
            group.alpha = Mathf.Min((life - age) / fadeTime,
                Mathf.MoveTowards(group.alpha, alpha, deltaTime * 8f));
            return true;
        }

        private void OnDisable()
        {
            Speaker = null;
            lastWords = false;
            dismissing = false;
        }

        private void Begin(EnemyData data, Vector3 head, string text, Vector2 fromHead)
        {
            isBoss = data.IsBoss;
            position = head;
            offset = isBoss ? new Vector2(bossSide, 0f) : fromHead;
            life = isBoss ? bossDuration : duration;
            age = 0f;
            dismissing = false;
            group.alpha = 1f;
            transform.localScale = Vector3.zero;
            line.text = text;
            back.Size = new Vector2(line.preferredWidth, line.preferredHeight) * TextScale + padding * 2f;
        }
    }
}
