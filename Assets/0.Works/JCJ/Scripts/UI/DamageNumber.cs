using System;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace JCJ
{
    /// <summary>맞은 위치에서 튀어 올라 사라지는 데미지 숫자.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class DamageNumber : MonoBehaviour
    {
        [Serializable]
        private struct Look
        {
            public Color color;
            [Min(0.1f)] public float scale;
        }

        // 글자를 두 배 크기로 만들어 줄여 그려야 4K에서도 흐려지지 않는다.
        private const float TextScale = 0.5f;
        private static readonly string[] CachedNumbers = new string[1000];

        [SerializeField] private Look blocked = new Look { color = new Color(0.7f, 0.76f, 0.85f), scale = 0.6f };
        [SerializeField] private Look body = new Look { color = Color.white, scale = 0.68f };
        [SerializeField] private Look weakPoint = new Look { color = new Color(1f, 0.85f, 0.25f), scale = 1f };
        [SerializeField] private Look finish = new Look { color = new Color(1f, 0.35f, 0.25f), scale = 1.35f };
        [SerializeField, Min(0.05f)] private float duration = 0.65f;
        [SerializeField, Min(0)] private float popTime = 0.12f;
        [SerializeField, Min(1)] private float popScale = 1.8f;
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(0)] private float startHeight = 80f;
        [SerializeField, Min(0)] private float rise = 140f;
        [SerializeField, Min(0)] private float spread = 60f;

        private Text text;
        private object source;
        private Vector3 worldPosition;
        private HitStyle style;
        private float amount;
        private float age;
        private float side;
        private int frame;

        /// <param name="hitSource">맞은 대상. 같은 대상의 피해를 합칠 때 쓴다</param>
        /// <param name="direction">좌우 방향(-1 또는 1). 번갈아 넣으면 연사해도 겹치지 않는다</param>
        internal void Show(object hitSource, Vector3 position, float direction)
        {
            if (!text) text = GetComponent<Text>();
            source = hitSource;
            frame = Time.frameCount;
            worldPosition = position;
            style = HitStyle.Blocked;
            amount = age = 0f;
            side = direction * Random.Range(0.6f, 1f);
            text.enabled = false;
            transform.SetAsLastSibling();
        }

        /// <summary>샷건처럼 같은 프레임에 같은 대상을 맞힌 피해는 하나로 합친다.</summary>
        internal bool TryAdd(object hitSource, float damage, HitStyle hitStyle)
        {
            if (frame != Time.frameCount || source != hitSource) return false;
            amount += damage;
            if (hitStyle > style) style = hitStyle;
            text.text = Format(Mathf.Max(1, Mathf.RoundToInt(amount)));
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

            var look = LookOf(style);
            var pop = popTime > 0f ? Mathf.Clamp01(age / popTime) : 1f;
            transform.localScale = Vector3.one *
                                   (Mathf.Lerp(popScale, 1f, pop) * look.scale * TextScale * resolution);
            look.color.a *= Mathf.Clamp01((1f - progress) * 2.5f);
            text.color = look.color;
            return true;
        }

        private void OnDisable() => source = null;

        private Look LookOf(HitStyle value) => value switch
        {
            HitStyle.Blocked => blocked,
            HitStyle.Body => body,
            HitStyle.WeakPoint => weakPoint,
            _ => finish,
        };

        // 연사 중 문자열이 계속 할당되지 않도록 자주 쓰는 숫자를 보관한다.
        private static string Format(int value)
        {
            if (value >= CachedNumbers.Length) return value.ToString();
            return CachedNumbers[value] ??= value.ToString();
        }
    }
}
