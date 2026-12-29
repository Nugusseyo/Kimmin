using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JCJ
{
    /// <summary>효과음의 중요도. 뒤에 있을수록 중요하다. 소리가 너무 많으면 중요하지 않은 것부터 작아지거나 나지 않는다.</summary>
    public enum SoundPriority { Low, Normal, High, Top }

    /// <summary>효과음 한 종류. 같은 소리가 이어져도 기계음처럼 들리지 않게 클립과 음높이를 바꾼다.</summary>
    [Serializable]
    public sealed class SoundCue
    {
        // 앞의 소리와 음높이가 이만큼은 다르게 한다. 1이면 음높이가 달라지는 폭의 절반이다.
        private const float MinPitchStep = 0.5f;

        [SerializeField] internal AudioClip[] clips = Array.Empty<AudioClip>();
        [Tooltip("클립마다 나올 비중. 클립과 같은 순서로 적는다. 비워 두면 고르게 나오고 같은 클립이 잇달아 나오지 않는다")]
        [SerializeField, Min(0)] internal float[] weights = Array.Empty<float>();
        [Tooltip("크기와 우선순위를 정한다. 타입마다의 크기는 JCJ/Resources/SoundTable에 있다")]
        [SerializeField] internal SoundKind kind = SoundKind.Attack;
        [Tooltip("같은 타입의 다른 소리보다 키우거나 줄일 크기(dB). 되도록 0으로 둔다")]
        [SerializeField, Range(-3, 3)] internal float trim;
        [Tooltip("음높이를 랜덤으로 낮추거나 높이는 폭. 0.1이면 90~110%")]
        [SerializeField, Range(0, 0.5f)] internal float pitchVariation = 0.06f;
        [Tooltip("이 시간 안에 다시 나면 무시한다. 여러 적이 한꺼번에 소리 낼 때 뭉개지지 않게 한다")]
        [SerializeField, Min(0)] internal float minInterval = 0.05f;

        [Header("겹칠 때")]
        [Tooltip("이 소리가 한꺼번에 날 수 있는 수. 넘으면 가장 먼저 난 것이 빠르게 작아지며 사라진다")]
        [SerializeField, Min(1)] internal int maxVoices = 3;
        [Tooltip("소리가 나고 이 시간(초) 동안 덜 중요한 소리를 줄인다. 0이면 줄이지 않는다")]
        [SerializeField, Min(0)] internal float focusTime;
        [Tooltip("그동안 덜 중요한 소리의 크기. 0.2면 20%")]
        [SerializeField, Range(0, 1)] internal float focusVolume = 0.5f;

        private int lastClip = -1;
        private float lastTime = float.NegativeInfinity;
        private float lastPitch;

        internal SoundPriority Priority => SoundTable.Current.PriorityOf(kind);
        /// <summary>낼 클립이 없는지.</summary>
        public bool IsEmpty => clips.Length == 0;

        /// <param name="index">낼 클립. 음수면 알아서 고른다</param>
        /// <returns>지금 낼 소리가 없거나 너무 잇달아 부르면 false</returns>
        public bool TryNext(float now, out AudioClip clip, out float pitch, int index = -1)
        {
            clip = null;
            pitch = 1f;
            // 데이터 파일에 든 소리는 에디터에서 다시 플레이해도 남아서, 마지막으로 난 시각이 지금보다 뒤일 수 있다.
            if (IsEmpty || index >= clips.Length || (now >= lastTime && now - lastTime < minInterval)) return false;

            lastTime = now;
            lastClip = index >= 0 ? index : weights.Length > 0 ? NextWeighted() : NextDifferent();
            clip = clips[lastClip];
            lastPitch = NextPitch();
            pitch = 1f + lastPitch * pitchVariation;
            return clip;
        }

        private int NextDifferent()
        {
            var index = Random.Range(0, clips.Length);
            return index == lastClip ? (index + 1) % clips.Length : index;
        }

        private int NextWeighted()
        {
            var count = Mathf.Min(clips.Length, weights.Length);
            var total = 0f;
            for (var i = 0; i < count; i++) total += weights[i];

            var pick = Random.Range(0f, total);
            for (var i = 0; i < count - 1; i++)
            {
                if (pick < weights[i]) return i;
                pick -= weights[i];
            }
            return count - 1;
        }

        // -1(가장 낮게)~1(가장 높게)에서 앞의 음높이와 가까운 구간을 빼고 고른다.
        private float NextPitch()
        {
            var below = Mathf.Max(0f, lastPitch - MinPitchStep + 1f);
            var above = Mathf.Max(0f, 1f - lastPitch - MinPitchStep);
            var pick = Random.Range(0f, below + above);
            return pick < below ? pick - 1f : lastPitch + MinPitchStep + (pick - below);
        }
    }
}
