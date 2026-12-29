using UnityEngine;

namespace JCJ
{
    /// <summary>효과음 하나를 내는 AudioSource. 더 중요한 소리가 나는 동안 스스로 작아졌다가 돌아온다.</summary>
    public sealed class SoundVoice
    {
        // 줄일 때는 빠르게, 되돌릴 때는 천천히 해야 중요한 소리가 또렷하고 되돌아오는 것이 거슬리지 않는다.
        private const float DuckTime = 0.08f;
        private const float RecoverTime = 0.6f;
        private const float FadeTime = 0.05f;
        // 음높이가 달라지는 소리는 크기도 이만큼(dB)까지 랜덤으로 다르게 한다.
        private const float VolumeVariation = 1f;

        private float pitch = 1f;
        private float volume;
        private float focus = 1f;
        private float fade = 1f;
        private float fadeTime = FadeTime;

        public SoundVoice(AudioSource source) => Source = source;

        public AudioSource Source { get; }
        public SoundCue Cue { get; private set; }
        public float StartTime { get; private set; }
        /// <summary>작아지며 사라지는 중인지.</summary>
        public bool IsFading { get; private set; }
        public bool IsPlaying => Source.isPlaying;
        /// <summary>게임 속 시각에 맞춰야 하는 소리인지. 슬로우 모션 동안 다른 소리보다 더, 시간과 똑같이 느려진다.</summary>
        internal bool FollowsTime { get; set; }
        public SoundPriority Priority => Cue.Priority;

        /// <param name="scale">소리의 원래 크기에 곱할 값</param>
        /// <param name="isLoop">FadeOut을 부를 때까지 되풀이할지</param>
        internal void Play(SoundCue cue, AudioClip clip, float pitch, float scale, float delay, bool isLoop = false)
        {
            Cue = cue;
            StartTime = Time.unscaledTime;
            IsFading = false;
            fade = 1f;
            var trim = cue.trim + (cue.pitchVariation > 0f ? Random.Range(-VolumeVariation, VolumeVariation) : 0f);
            volume = SoundTable.Current.VolumeOf(cue.kind, clip, trim) * scale;
            focus = SoundFocus.VolumeOf(cue.Priority);

            Source.clip = clip;
            SetPitch(pitch);
            Source.loop = isLoop;
            // AudioSource는 값이 작을수록 중요하다. 한꺼번에 낼 수 있는 수를 넘으면 큰 것부터 들리지 않는다.
            Source.priority = 192 - (int)cue.Priority * 64;
            ApplyVolume();
            Source.time = SoundTable.Current.LeadOf(clip);
            if (delay > 0f) Source.PlayDelayed(delay);
            else Source.Play();

            if (cue.focusTime > 0f) SoundFocus.Request(cue.Priority, cue.focusVolume, delay + cue.focusTime);
        }

        public void Stop() => Source.Stop();

        /// <summary>슬로우 모션이 아닐 때의 음높이를 바꾼다.</summary>
        internal void SetPitch(float value)
        {
            pitch = value;
            ApplyPitch();
        }

        /// <summary>time초에 걸쳐 작아지다가 끊긴다.</summary>
        internal void FadeOut(float time = FadeTime)
        {
            IsFading = true;
            fadeTime = Mathf.Max(time, 0.001f);
        }

        /// <summary>작아지던 소리를 그 자리에서 이어서 낸다.</summary>
        internal void Resume() => IsFading = false;

        internal void Tick(float deltaTime)
        {
            if (Cue == null || !IsPlaying) return;

            var target = SoundFocus.VolumeOf(Cue.Priority);
            focus = Mathf.MoveTowards(focus, target, deltaTime / (target < focus ? DuckTime : RecoverTime));
            fade = IsFading
                ? Mathf.MoveTowards(fade, 0f, deltaTime / fadeTime)
                : Mathf.MoveTowards(fade, 1f, deltaTime / FadeTime);

            ApplyVolume();
            ApplyPitch();
            if (fade <= 0f) Stop();
        }

        private void ApplyVolume() => Source.volume = volume * focus * fade;

        private void ApplyPitch() => Source.pitch = pitch * (FollowsTime ? SlowMotion.Scale : SlowMotion.SoundSpeed);
    }
}
