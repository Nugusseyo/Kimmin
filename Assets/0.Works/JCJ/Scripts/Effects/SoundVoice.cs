using UnityEngine;

namespace JCJ
{
    /// <summary>효과음 하나를 내는 AudioSource. 더 중요한 소리가 나는 동안 스스로 작아졌다가 돌아온다.</summary>
    public sealed class SoundVoice
    {
        // 줄일 때는 빠르게, 되돌릴 때는 천천히 해야 중요한 소리가 또렷하고 되돌아오는 것이 거슬리지 않는다.
        private const float DuckTime = 0.08f;
        private const float RecoverTime = 0.6f;
        private const float FadeOutTime = 0.05f;

        private float volume;
        private float focus = 1f;
        private float fade = 1f;

        public SoundVoice(AudioSource source) => Source = source;

        public AudioSource Source { get; }
        public SoundCue Cue { get; private set; }
        public float StartTime { get; private set; }
        /// <summary>자리를 내주느라 작아지며 사라지는 중인지.</summary>
        public bool IsFading { get; private set; }
        public bool IsPlaying => Source.isPlaying;
        public SoundPriority Priority => Cue.priority;

        /// <param name="scale">소리의 원래 크기에 곱할 값</param>
        internal void Play(SoundCue cue, AudioClip clip, float pitch, float scale, float delay)
        {
            Cue = cue;
            StartTime = Time.unscaledTime;
            IsFading = false;
            fade = 1f;
            volume = cue.volume * scale;
            focus = SoundFocus.VolumeOf(cue.priority);

            Source.clip = clip;
            Source.pitch = pitch;
            // AudioSource는 값이 작을수록 중요하다. 한꺼번에 낼 수 있는 수를 넘으면 큰 것부터 들리지 않는다.
            Source.priority = 192 - (int)cue.priority * 64;
            ApplyVolume();
            Source.PlayDelayed(delay);

            if (cue.focusTime > 0f) SoundFocus.Request(cue.priority, cue.focusVolume, delay + cue.focusTime);
        }

        public void Stop() => Source.Stop();

        internal void FadeOut() => IsFading = true;

        internal void Tick(float deltaTime)
        {
            if (Cue == null || !IsPlaying) return;

            var target = SoundFocus.VolumeOf(Cue.priority);
            focus = Mathf.MoveTowards(focus, target, deltaTime / (target < focus ? DuckTime : RecoverTime));
            if (IsFading) fade = Mathf.MoveTowards(fade, 0f, deltaTime / FadeOutTime);

            ApplyVolume();
            if (fade <= 0f) Stop();
        }

        private void ApplyVolume() => Source.volume = volume * focus * fade;
    }
}
