using UnityEngine;
using UnityEngine.Audio;

namespace JCJ
{
    /// <summary>
    /// EnemyEvents를 듣고 효과음을 낸다. 씬에 하나만 둔다.
    /// AudioSource를 정해진 수만큼 돌려 쓰므로 소리가 많아도 오브젝트가 늘지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySounds : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] private float masterVolume = 1f;
        [Tooltip("비워두면 믹서를 거치지 않는다")]
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Min(1)] private int voiceCount = 16;
        [Tooltip("0이면 어디서 나도 같은 크기, 1이면 위치와 거리를 그대로 반영")]
        [SerializeField, Range(0, 1)] private float spatialBlend = 0.6f;
        [SerializeField, Min(0.1f)] private float fullVolumeDistance = 20f;

        [Header("보스")]
        [SerializeField] internal SoundCue land = new SoundCue();
        [SerializeField] internal SoundCue footstep = new SoundCue();
        [Tooltip("이 세기 이상의 울림은 발걸음이 아니라 착지로 본다")]
        [SerializeField, Range(0, 1)] private float landStrength = 0.6f;
        [SerializeField] internal SoundCue bossShout = new SoundCue();

        [Header("일반")]
        [SerializeField] internal SoundCue shout = new SoundCue();
        [SerializeField] internal SoundCue bodyHit = new SoundCue();
        [SerializeField] internal SoundCue weakPointHit = new SoundCue();
        [SerializeField] internal SoundCue weakPointBreak = new SoundCue();

        private AudioSource[] voices;
        private int next;

        private void Awake()
        {
            voices = new AudioSource[voiceCount];
            for (var i = 0; i < voices.Length; i++)
            {
                var voice = new GameObject("Voice").AddComponent<AudioSource>();
                voice.transform.SetParent(transform, false);
                voice.playOnAwake = false;
                voice.dopplerLevel = 0f;
                voice.spatialBlend = spatialBlend;
                voice.minDistance = fullVolumeDistance;
                voice.maxDistance = fullVolumeDistance * 10f;
                voice.outputAudioMixerGroup = output;
                voices[i] = voice;
            }
        }

        private void OnEnable()
        {
            EnemyEvents.GroundShaken += OnGroundShaken;
            EnemyEvents.Shouted += OnShouted;
            EnemyEvents.BodyHit += OnBodyHit;
            EnemyEvents.WeakPointHit += OnWeakPointHit;
        }

        private void OnDisable()
        {
            EnemyEvents.GroundShaken -= OnGroundShaken;
            EnemyEvents.Shouted -= OnShouted;
            EnemyEvents.BodyHit -= OnBodyHit;
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
        }

        private void OnGroundShaken(GroundShakeInfo info) =>
            Play(info.Strength >= landStrength ? land : footstep, info.Position);

        private void OnShouted(ShoutInfo info) => Play(info.IsBoss ? bossShout : shout, info.Position);

        private void OnBodyHit(BodyHitInfo info) => Play(bodyHit, info.Position);

        private void OnWeakPointHit(WeakPointHitInfo info) =>
            Play(info.Broke ? weakPointBreak : weakPointHit, info.Position);

        private void Play(SoundCue cue, Vector3 position)
        {
            if (!cue.TryNext(Time.unscaledTime, out var clip, out var pitch)) return;

            var voice = NextVoice();
            voice.transform.position = position;
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = cue.volume * masterVolume;
            voice.Play();
        }

        // 쉬는 것부터 쓰고, 모두 재생 중이면 가장 오래전에 시작한 것을 끊는다.
        private AudioSource NextVoice()
        {
            for (var i = 0; i < voices.Length; i++)
            {
                var index = (next + i) % voices.Length;
                if (voices[index].isPlaying) continue;
                next = index;
                break;
            }
            var voice = voices[next];
            next = (next + 1) % voices.Length;
            return voice;
        }
    }
}
