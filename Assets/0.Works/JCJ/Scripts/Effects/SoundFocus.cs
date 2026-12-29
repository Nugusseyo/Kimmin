using UnityEngine;

namespace JCJ
{
    /// <summary>중요한 소리가 나는 동안 덜 중요한 소리를 줄인다. 적, 무기, 게임의 모든 효과음이 함께 따른다.</summary>
    public static class SoundFocus
    {
        private static SoundPriority priority;
        private static float volume;
        private static float endTime;

        private static bool IsActive => Time.unscaledTime < endTime;

        /// <summary>duration초 동안 priority보다 덜 중요한 소리를 othersVolume배로 줄인다. 더 중요한 소리가 줄이는 중이면 무시한다.</summary>
        public static void Request(SoundPriority from, float othersVolume, float duration)
        {
            var end = Time.unscaledTime + duration;
            if (IsActive)
            {
                if (from < priority) return;
                if (from == priority)
                {
                    volume = Mathf.Min(volume, othersVolume);
                    endTime = Mathf.Max(endTime, end);
                    return;
                }
            }

            priority = from;
            volume = othersVolume;
            endTime = end;
        }

        /// <summary>지금 이 중요도의 소리에 곱할 크기.</summary>
        public static float VolumeOf(SoundPriority of) => IsActive && of < priority ? volume : 1f;

        // 에디터에서는 플레이를 다시 시작해도 static 값이 남는다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => endTime = 0f;
    }
}
