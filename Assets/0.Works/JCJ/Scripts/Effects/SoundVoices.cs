using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 정해진 수의 SoundVoice를 돌려 쓴다. 소리가 많아도 오브젝트가 늘지 않고, 자리가 모자라면 덜 중요한 소리가 양보한다.
    /// </summary>
    public sealed class SoundVoices
    {
        // 자리가 다 찼을 때 덜 중요한 소리의 크기. 소리가 많이 겹칠수록 이 크기에 가까워진다.
        private const float CrowdedVolume = 0.5f;

        private readonly SoundVoice[] voices;

        public SoundVoices(int count, Func<AudioSource> create)
        {
            voices = new SoundVoice[count];
            for (var i = 0; i < count; i++) voices[i] = new SoundVoice(create());
        }

        /// <param name="isLoop">FadeOut을 부를 때까지 되풀이할지</param>
        /// <param name="index">낼 클립. 음수면 알아서 고른다</param>
        /// <returns>소리를 낸 자리. 너무 잇달아 부르거나 더 중요한 소리로 자리가 다 찼으면 null</returns>
        public SoundVoice Play(SoundCue cue, float scale = 1f, float delay = 0f, bool isLoop = false, int index = -1)
        {
            if (!cue.TryNext(Time.unscaledTime, out var clip, out var pitch, index)) return null;

            LimitSame(cue);
            var voice = FindVoice(cue.Priority);
            if (voice == null) return null;

            if (cue.Priority == SoundPriority.Low) scale *= Mathf.Lerp(1f, CrowdedVolume, (float)CountPlaying() / voices.Length);
            voice.Play(cue, clip, pitch, scale, delay, isLoop);
            return voice;
        }

        /// <summary>소리의 크기를 다듬는다. 매 프레임 부른다.</summary>
        public void Tick(float deltaTime)
        {
            foreach (var voice in voices) voice.Tick(deltaTime);
        }

        public void SetPaused(bool isPaused)
        {
            foreach (var voice in voices)
            {
                if (isPaused) voice.Source.Pause();
                else voice.Source.UnPause();
            }
        }

        private int CountPlaying()
        {
            var count = 0;
            foreach (var voice in voices)
                if (voice.IsPlaying) count++;
            return count;
        }

        // 같은 소리가 여러 겹으로 뭉치지 않게, 새 소리의 자리를 하나 남기고 오래된 것을 내보낸다.
        private void LimitSame(SoundCue cue)
        {
            var count = 0;
            SoundVoice oldest = null;
            foreach (var voice in voices)
            {
                if (voice.Cue != cue || voice.IsFading || !voice.IsPlaying) continue;
                count++;
                if (oldest == null || voice.StartTime < oldest.StartTime) oldest = voice;
            }
            if (count >= cue.maxVoices) oldest?.FadeOut();
        }

        // 쉬는 자리가 없으면 가장 덜 중요한 것 가운데 가장 오래된 것을 끊는다. 모두 더 중요하면 새 소리를 내지 않는다.
        private SoundVoice FindVoice(SoundPriority priority)
        {
            SoundVoice weakest = null;
            foreach (var voice in voices)
            {
                if (!voice.IsPlaying) return voice;
                if (weakest == null || IsWeaker(voice, weakest)) weakest = voice;
            }
            return weakest.IsFading || weakest.Priority <= priority ? weakest : null;
        }

        private static bool IsWeaker(SoundVoice a, SoundVoice b)
        {
            if (a.IsFading != b.IsFading) return a.IsFading;
            if (a.Priority != b.Priority) return a.Priority < b.Priority;
            return a.StartTime < b.StartTime;
        }
    }
}
