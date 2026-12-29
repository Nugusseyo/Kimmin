using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>
    /// 말하는 적의 머리 옆 위에 붙어 한마디를 보여주는 말풍선. 꼬리는 입에 닿아 있고 몸통은 조금 늦게 따라온다.
    /// 멀리 있는 적의 말은 작게 보인다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpeechBubble : MonoBehaviour
    {
        // 글자를 두 배 크기로 만들어 줄여 그려야 4K에서도 흐려지지 않는다.
        private const float TextScale = 0.5f;

        [SerializeField] internal Text line;
        [SerializeField] internal BubbleGraphic back;
        [SerializeField] internal CanvasGroup group;
        [SerializeField, Min(0.5f)] private float duration = 1.9f;
        [Tooltip("쓰러지며 남기는 말이 떠 있는 시간")]
        [SerializeField, Min(0.5f)] private float lastWordsDuration = 1.3f;
        [Tooltip("쓰러지며 남기는 말의 꼬리가 사라지는 데 걸리는 시간")]
        [SerializeField, Min(0.01f)] private float tailTime = 0.6f;
        [SerializeField, Min(0.5f)] private float bossDuration = 3.2f;
        [SerializeField, Min(0.01f)] private float popTime = 0.18f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.2f;
        [Tooltip("몸통이 적을 따라잡는 데 걸리는 시간. 꼬리 끝은 늘 입에 붙어 있다")]
        [SerializeField, Min(0f)] private float followTime = 0.08f;
        [Tooltip("조준점이 말풍선에 가까워지면 뒤의 적이 보이도록 이만큼 흐려진다")]
        [SerializeField, Range(0, 1)] private float aimedAlpha = 0.25f;
        [Tooltip("보스의 말은 조준점이 겹쳐도 읽을 수 있어야 한다")]
        [SerializeField, Range(0, 1)] private float bossAimedAlpha = 0.65f;
        [Header("멀리 있는 적")]
        [Tooltip("멀리 있는 적의 말풍선 크기")]
        [SerializeField, Range(0.5f, 1)] private float farSize = 0.72f;
        [Tooltip("1m가 화면에서 이보다 작아 보이면 가장 작게, y보다 크면 온전한 크기로 띄운다(1080p 기준 픽셀)")]
        [SerializeField] private Vector2 sizeRange = new Vector2(35f, 95f);
        [Header("적의 몸 기준(m)")]
        [Tooltip("머리 꼭대기에서 입까지")]
        [SerializeField, Min(0)] private float mouth = 0.3f;
        [Tooltip("얼굴 가운데에서 꼬리 끝까지 옆으로 떨어진 거리")]
        [SerializeField, Min(0)] private float cheek = 0.2f;
        [SerializeField, Min(0)] private float bossMouth = 1.5f;
        [SerializeField, Min(0)] private float bossCheek = 0.6f;
        [Header("1080p 기준 픽셀")]
        [SerializeField] private Vector2 padding = new Vector2(18f, 9f);
        [Tooltip("꼬리의 최대 길이")]
        [SerializeField, Min(0)] private float tail = 90f;
        [Tooltip("머리 꼭대기에서 말풍선 아래 끝까지. 체력바를 피하는 높이다")]
        [SerializeField, Min(0)] private float lift = 24f;
        [Tooltip("약점 마커와 체력바를 피해야 하는 적의 높이")]
        [SerializeField, Min(0)] private float weakPointLift = 30f;
        [Tooltip("정예는 체력바 위의 글자를 피해 이만큼 더 띄운다")]
        [SerializeField, Min(0)] private float eliteLift = 24f;
        [Tooltip("얼굴 가운데에서 말풍선의 안쪽 끝까지")]
        [SerializeField] private float side = 12f;
        [Tooltip("약점이 있는 적은 마커를 피해 이만큼 비켜 띄운다")]
        [SerializeField] private float weakPointSide = 42f;
        [SerializeField, Min(1)] private float bossSize = 1.35f;
        [Tooltip("보스의 말은 얼굴을 가리지 않게 입 옆에 띄운다. 꼬리 끝에서 말풍선까지의 거리")]
        [SerializeField, Min(0)] private float bossSide = 34f;
        [Tooltip("쓰러지며 남긴 말이 사라질 때까지 떠오르는 높이")]
        [SerializeField, Min(0)] private float rise = 36f;
        [Tooltip("조준점이 말풍선에서 이만큼 안에 들어오면 흐려진다")]
        [SerializeField, Min(0)] private float aimMargin = 24f;
        [Tooltip("보스 체력바와 띠를 가리지 않도록 이보다 위로는 올라가지 않는다")]
        [SerializeField, Min(0)] private float topLimit = 255f;

        private Vector3 position;
        private Vector2 body;
        private Vector2 velocity;
        private float above;
        private float beside;
        private float power = 1f;
        private float life;
        private float age;
        private bool isBoss;
        private bool isPlaced;
        private bool lastWords;
        private bool dismissing;

        /// <summary>말하는 적. 쓰러지며 남긴 말이면 비어 있다.</summary>
        internal Enemy Speaker { get; private set; }
        internal Vector3 Position => position;
        /// <summary>머리의 어느 쪽에 띄울지. 1이면 화면 오른쪽, -1이면 왼쪽이다.</summary>
        internal float Direction { get; set; } = 1f;
        internal bool CanTurn => !isBoss;

        internal void Shout(Enemy speaker, string text)
        {
            Speaker = speaker;
            lastWords = false;
            var hasWeakPoint = speaker.WeakPoints.Count > 0;
            above = hasWeakPoint ? weakPointLift : lift;
            beside = hasWeakPoint ? weakPointSide : side;
            if (speaker.IsElite) above += eliteLift;
            Begin(speaker.Data, speaker.HeadPosition, text, duration);
        }

        internal void SayLastWords(in EnemyKilledInfo info, string text)
        {
            Speaker = null;
            lastWords = true;
            above = lift;
            beside = side;
            Begin(info.Data, info.HeadPosition, text, lastWordsDuration);
        }

        /// <summary>direction 쪽에 띄울 때 화면에서 차지할 자리(픽셀).</summary>
        internal Rect AreaAt(Camera view, float direction)
        {
            var place = PlaceAt(view, direction);
            return new Rect(place.Center - place.Half, place.Half * 2f);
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

            if (view.WorldToScreenPoint(position).z <= view.nearClipPlane)
            {
                group.alpha = 0f;
                return true;
            }

            var place = PlaceAt(view, Direction);
            // 처음에는 제자리에서 시작하고, 그 뒤로는 적의 움직임을 조금 늦게 따라가 몸에 매달린 것처럼 보인다.
            if (!isPlaced || followTime <= 0f) body = place.Center;
            else body = Vector2.SmoothDamp(body, place.Center, ref velocity, followTime, Mathf.Infinity, Mathf.Max(deltaTime, 0.0001f));
            isPlaced = true;

            // 입에서 튀어나오며 커진다.
            var pop = EaseOutBack(Mathf.Clamp01(age / popTime));
            var scale = place.Scale * Mathf.Max(0.05f, pop);
            var center = Vector2.LerpUnclamped(place.Tip, body, pop);
            transform.position = center;
            transform.localScale = Vector3.one * scale;
            // 쓰러진 몸은 자리를 떠나므로, 넘어지는 동안 꼬리를 거두고 말만 떠올라 사라진다.
            var reach = lastWords && !isBoss ? tail * Mathf.Clamp01(1f - age / tailTime) : tail;
            back.PointTo((place.Tip - center) / scale, reach);

            var aim = aimPoint - center;
            var margin = aimMargin * place.Scale;
            var isAimed = Mathf.Abs(aim.x) < place.Half.x + margin && Mathf.Abs(aim.y) < place.Half.y + margin;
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

        private void Begin(EnemyData data, Vector3 head, string text, float time)
        {
            isBoss = data.IsBoss;
            position = head;
            power = Speaker ? Speaker.BodyScale : 1f;
            life = isBoss ? bossDuration : time;
            age = 0f;
            Direction = 1f;
            isPlaced = false;
            velocity = Vector2.zero;
            dismissing = false;
            group.alpha = 1f;
            transform.localScale = Vector3.zero;
            line.text = text;
            back.Size = new Vector2(line.preferredWidth, line.preferredHeight) * TextScale + padding * 2f;
        }

        private Place PlaceAt(Camera view, float direction)
        {
            var pixel = HudScale.Follow(view);
            Vector2 head = view.WorldToScreenPoint(position);
            var meter = Vector2.Distance(head, view.WorldToScreenPoint(position + view.transform.up)) * power;
            var scale = pixel * (isBoss ? bossSize : Mathf.Lerp(farSize, 1f, Mathf.InverseLerp(sizeRange.x, sizeRange.y, meter / pixel)));
            var half = back.Size * (0.5f * scale);

            var tip = head + new Vector2(direction * (isBoss ? bossCheek : cheek), -(isBoss ? bossMouth : mouth)) * meter;
            Vector2 center;
            if (isBoss) center = tip + new Vector2(direction * (bossSide * scale + half.x), half.y * 0.6f);
            else center = head + new Vector2(direction * (beside * scale + half.x), above * pixel + half.y);
            if (lastWords)
            {
                var lifted = rise * pixel * Mathf.Clamp01(age / life);
                center.y += lifted;
                tip.y += lifted;
            }

            center.x = Mathf.Clamp(center.x, half.x, view.pixelWidth - half.x);
            center.y = Mathf.Min(center.y, view.pixelHeight - topLimit * HudScale.Fixed(view) - half.y);
            return new Place(center, half, tip, scale);
        }

        private static float EaseOutBack(float t)
        {
            const float overshoot = 1.4f;
            t -= 1f;
            return 1f + t * t * ((overshoot + 1f) * t + overshoot);
        }

        private readonly struct Place
        {
            public readonly Vector2 Center;
            public readonly Vector2 Half;
            /// <summary>꼬리 끝이 닿는 입가.</summary>
            public readonly Vector2 Tip;
            public readonly float Scale;

            public Place(Vector2 center, Vector2 half, Vector2 tip, float scale)
            {
                Center = center;
                Half = half;
                Tip = tip;
                Scale = scale;
            }
        }
    }
}
