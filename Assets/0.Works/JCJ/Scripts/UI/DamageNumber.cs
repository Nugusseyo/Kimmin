using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>맞은 위치에서 튀어 올라 사라지는 데미지 숫자.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class DamageNumber : MonoBehaviour
    {
        private static readonly string[] CachedNumbers = new string[1000];

        [SerializeField] private Color hitColor = new Color(1f, 0.85f, 0.25f);
        [SerializeField] private Color finishColor = new Color(1f, 0.35f, 0.25f);
        [SerializeField, Min(0.05f)] private float duration = 0.65f;
        [SerializeField, Min(0)] private float popTime = 0.12f;
        [SerializeField, Min(1)] private float popScale = 1.8f;
        [SerializeField, Min(1)] private float finishScale = 1.45f;
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(0)] private float startHeight = 50f;
        [SerializeField, Min(0)] private float rise = 140f;
        [SerializeField, Min(0)] private float spread = 60f;

        private Text text;
        private Vector3 worldPosition;
        private float amount;
        private float age;
        private float side;
        private bool finish;
        private EnemyWeakPoint source;
        private int frame;

        /// <param name="direction">좌우 방향(-1 또는 1). 번갈아 넣으면 연사해도 겹치지 않는다</param>
        internal void Show(in WeakPointHitInfo info, float direction)
        {
            if (!text) text = GetComponent<Text>();
            source = info.WeakPoint;
            frame = Time.frameCount;
            worldPosition = info.Position;
            amount = age = 0f;
            side = direction * Random.Range(0.6f, 1f);
            finish = false;
            text.enabled = false;
            transform.SetAsLastSibling();
            Add(info);
        }

        /// <summary>샷건처럼 같은 프레임에 같은 약점을 맞힌 피해는 하나로 합친다.</summary>
        internal bool TryMerge(in WeakPointHitInfo info)
        {
            if (frame != Time.frameCount || source != info.WeakPoint) return false;
            Add(info);
            return true;
        }

        /// <returns>표시가 끝나 반납해도 되면 false</returns>
        internal bool Tick(Camera view, float resolution, float deltaTime)
        {
            age += deltaTime;
            if (age >= duration) return false;

            var screen = view.WorldToScreenPoint(worldPosition);
            text.enabled = screen.z > view.nearClipPlane;
            if (!text.enabled) return true;

            var progress = age / duration;
            var eased = 1f - (1f - progress) * (1f - progress);
            screen.x += side * spread * (0.4f + 0.6f * eased) * resolution;
            // 일정한 속도로 올라가야 연속된 숫자의 간격이 유지된다.
            screen.y += (startHeight + rise * progress) * resolution;
            screen.z = 0f;
            transform.position = screen;

            var pop = popTime > 0f ? Mathf.Clamp01(age / popTime) : 1f;
            transform.localScale = Vector3.one *
                                   (Mathf.Lerp(popScale, 1f, pop) * (finish ? finishScale : 1f) * resolution);

            var tint = finish ? finishColor : hitColor;
            tint.a *= Mathf.Clamp01((1f - progress) * 2.5f);
            text.color = tint;
            return true;
        }

        private void OnDisable() => source = null;

        private void Add(in WeakPointHitInfo info)
        {
            amount += info.Damage;
            finish |= info.Broke || info.Killed;
            text.text = Format(Mathf.Max(1, Mathf.RoundToInt(amount)));
        }

        // 연사 중 문자열이 계속 할당되지 않도록 자주 쓰는 숫자를 보관한다.
        private static string Format(int value)
        {
            if (value >= CachedNumbers.Length) return value.ToString();
            return CachedNumbers[value] ??= value.ToString();
        }
    }
}
