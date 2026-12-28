using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JCJ
{
    /// <summary>효과음 한 종류. 같은 소리가 이어져도 기계음처럼 들리지 않게 클립과 음높이를 바꾼다.</summary>
    [Serializable]
    public sealed class SoundCue
    {
        [SerializeField] internal AudioClip[] clips = Array.Empty<AudioClip>();
        [SerializeField, Range(0, 1)] internal float volume = 1f;
        [SerializeField, Range(0, 0.5f)] internal float pitchVariation = 0.06f;
        [Tooltip("이 시간 안에 다시 나면 무시한다. 여러 적이 한꺼번에 소리 낼 때 뭉개지지 않게 한다")]
        [SerializeField, Min(0)] internal float minInterval = 0.05f;

        private int lastClip = -1;
        private float lastTime = float.NegativeInfinity;

        public float Volume => volume;

        /// <returns>지금 낼 소리가 없거나 너무 잇달아 부르면 false</returns>
        public bool TryNext(float now, out AudioClip clip, out float pitch)
        {
            clip = null;
            pitch = 1f;
            if (clips.Length == 0 || now - lastTime < minInterval) return false;

            lastTime = now;
            var index = Random.Range(0, clips.Length);
            if (index == lastClip) index = (index + 1) % clips.Length;
            lastClip = index;
            clip = clips[index];
            pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            return clip;
        }
    }
}
