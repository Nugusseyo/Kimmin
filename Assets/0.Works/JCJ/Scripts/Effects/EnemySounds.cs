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
        [SerializeField] internal AudioMixerGroup output;
        [SerializeField, Min(1)] private int voiceCount = 16;
        [Tooltip("0이면 어디서 나도 같은 크기, 1이면 위치와 거리를 그대로 반영")]
        [SerializeField, Range(0, 1)] private float spatialBlend = 0.6f;
        [SerializeField, Min(0.1f)] private float fullVolumeDistance = 20f;

        [Header("보스")]
        [SerializeField] internal SoundCue land = new SoundCue();
        [SerializeField] internal SoundCue footstep = new SoundCue();
        [SerializeField] internal SoundCue bossShout = new SoundCue();
        [SerializeField] internal SoundCue bossWarning = new SoundCue();
        [SerializeField] internal SoundCue bossEnrage = new SoundCue();
        [SerializeField] internal SoundCue chargeStart = new SoundCue();
        [SerializeField] internal SoundCue chargeBlast = new SoundCue();
        [SerializeField] internal SoundCue chargeStopped = new SoundCue();
        [SerializeField] internal SoundCue bossDeath = new SoundCue();

        [Header("공격")]
        [SerializeField] internal SoundCue shout = new SoundCue();
        [SerializeField] internal SoundCue swing = new SoundCue();
        [SerializeField] internal SoundCue slam = new SoundCue();
        [SerializeField] internal SoundCue blaster = new SoundCue();
        [SerializeField] internal SoundCue largeShot = new SoundCue();

        [Header("피격")]
        [SerializeField] internal SoundCue bodyHit = new SoundCue();
        [SerializeField] internal SoundCue shieldHit = new SoundCue();
        [SerializeField] internal SoundCue weakPointHit = new SoundCue();
        [SerializeField] internal SoundCue weakPointBreak = new SoundCue();
        [SerializeField] internal SoundCue shotDown = new SoundCue();
        [SerializeField] internal SoundCue largeShotDown = new SoundCue();
        [SerializeField] internal SoundCue kill = new SoundCue();

        [Header("정예")]
        [SerializeField] internal SoundCue eliteSpawn = new SoundCue();
        [Tooltip("정예나 보스를 쓰러뜨려 골드가 쏟아질 때")]
        [SerializeField] internal SoundCue goldBurst = new SoundCue();

        private AudioSource[] voices;
        // 보스의 말은 겹치지 않고 새 말이 앞의 말을 끊는다. 쓰러지면 바로 멈춘다.
        private AudioSource bossVoice;
        // 모으는 소리는 몇 초 이어지므로 따로 두어, 그동안의 외침이 끊지 않고 모으기가 끝날 때 함께 멈춘다.
        private AudioSource chargeVoice;
        private Enemy boss;
        private BossController bossAttack;
        private bool chargeFitted;
        private bool paused;
        private int next;

        private void Awake()
        {
            voices = new AudioSource[voiceCount];
            for (var i = 0; i < voices.Length; i++) voices[i] = CreateVoice("Voice");
            bossVoice = CreateVoice("Boss Voice");
            chargeVoice = CreateVoice("Charge Voice");
        }

        private void OnEnable()
        {
            EnemyEvents.Spawned += OnSpawned;
            EnemyEvents.GroundShaken += OnGroundShaken;
            EnemyEvents.BossMoment += OnBossMoment;
            EnemyEvents.Attacked += OnAttacked;
            EnemyEvents.BodyHit += OnBodyHit;
            EnemyEvents.WeakPointHit += OnWeakPointHit;
            EnemyEvents.ProjectileFired += OnProjectileFired;
            EnemyEvents.ProjectileShotDown += OnProjectileShotDown;
            EnemyEvents.Killed += OnKilled;
        }

        private void OnDisable()
        {
            EnemyEvents.Spawned -= OnSpawned;
            EnemyEvents.GroundShaken -= OnGroundShaken;
            EnemyEvents.BossMoment -= OnBossMoment;
            EnemyEvents.Attacked -= OnAttacked;
            EnemyEvents.BodyHit -= OnBodyHit;
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
            EnemyEvents.ProjectileFired -= OnProjectileFired;
            EnemyEvents.ProjectileShotDown -= OnProjectileShotDown;
            EnemyEvents.Killed -= OnKilled;
        }

        private void Update()
        {
            PauseWithGame();
            // 보스가 모으다 말고 물러나거나 환호하면 따로 알림이 없다.
            if (!boss || boss.State != EnemyState.Attacking) chargeVoice.Stop();
            else if (!chargeFitted && chargeVoice.isPlaying) FitCharge(Time.deltaTime);
        }

        // 상점이나 설정이 시간을 멈춘 동안 긴 소리가 혼자 끝까지 나가지 않게 한다.
        private void PauseWithGame()
        {
            if (paused == (Time.timeScale == 0f)) return;
            paused = !paused;
            foreach (var voice in voices) SetPaused(voice);
            SetPaused(bossVoice);
            SetPaused(chargeVoice);
        }

        private void SetPaused(AudioSource voice)
        {
            if (paused) voice.Pause();
            else voice.UnPause();
        }

        // 분노하면 모으는 시간이 짧아진다. 첫 프레임에 줄어든 비율로 전체 시간을 셈해, 소리의 절정을 발사에 맞춘다.
        private void FitCharge(float deltaTime)
        {
            var passed = 1f - bossAttack.CastRatio;
            if (passed is <= 0f or >= 1f) return;
            chargeFitted = true;
            chargeVoice.pitch = chargeVoice.clip.length * passed / deltaTime;
        }

        private void OnSpawned(EnemySpawnedInfo info)
        {
            if (info.Enemy.Data.IsBoss)
            {
                boss = info.Enemy;
                bossAttack = boss.GetComponent<BossController>();
            }
            else if (info.Enemy.IsElite) Play(eliteSpawn, info.Position);
        }

        private void OnGroundShaken(GroundShakeInfo info) => Play(info.Kind switch
        {
            GroundShakeKind.Step => footstep,
            GroundShakeKind.Impact => land,
            _ => chargeBlast,
        }, info.Position);

        private void OnBossMoment(BossMomentInfo info)
        {
            switch (info.Moment)
            {
                case BossMoment.Incoming: Play(bossWarning, info.Position); break;
                case BossMoment.Enraged: Play(bossEnrage, info.Position); break;
                case BossMoment.ChargeStarted:
                    PlayOn(chargeVoice, chargeStart, info.Position);
                    chargeFitted = false;
                    break;
                case BossMoment.ChargeStopped:
                    chargeVoice.Stop();
                    Play(chargeStopped, info.Position);
                    break;
            }
        }

        private void OnAttacked(EnemyAttackInfo info)
        {
            switch (info.Kind)
            {
                case AttackKind.Swing: Play(swing, info.Position); break;
                case AttackKind.Slam: Play(slam, info.Position); break;
                case AttackKind.Shout: Play(shout, info.Position); break;
                case AttackKind.Blaster: Play(blaster, info.Position); break;
                case AttackKind.BossShout:
                    chargeVoice.Stop();
                    Speak(bossShout, info.Position);
                    break;
            }
        }

        private void OnBodyHit(BodyHitInfo info) => Play(info.Blocked ? shieldHit : bodyHit, info.Position);

        private void OnWeakPointHit(WeakPointHitInfo info) =>
            Play(info.Broke ? weakPointBreak : weakPointHit, info.Position);

        private void OnProjectileFired(ProjectileFiredInfo info)
        {
            var muzzle = info.Projectile.transform;
            if (muzzle.localScale.x >= EnemyEffects.LargeProjectile) Play(largeShot, muzzle.position);
        }

        private void OnProjectileShotDown(ProjectileShotDownInfo info) =>
            Play(info.Size >= EnemyEffects.LargeProjectile ? largeShotDown : shotDown, info.Position);

        private void OnKilled(EnemyKilledInfo info)
        {
            if (info.Data.IsBoss) Speak(bossDeath, info.Position);
            else Play(kill, info.Position);
            if (info.Data.IsBoss || info.IsElite) Play(goldBurst, info.HeadPosition);
        }

        private void Play(SoundCue cue, Vector3 position) => PlayOn(null, cue, position);

        private void Speak(SoundCue cue, Vector3 position) => PlayOn(bossVoice, cue, position);

        private void PlayOn(AudioSource voice, SoundCue cue, Vector3 position)
        {
            if (!cue.TryNext(Time.unscaledTime, out var clip, out var pitch)) return;
            if (!voice) voice = NextVoice();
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

        private AudioSource CreateVoice(string voiceName)
        {
            var voice = new GameObject(voiceName).AddComponent<AudioSource>();
            voice.transform.SetParent(transform, false);
            voice.playOnAwake = false;
            voice.dopplerLevel = 0f;
            voice.spatialBlend = spatialBlend;
            voice.minDistance = fullVolumeDistance;
            voice.maxDistance = fullVolumeDistance * 10f;
            voice.outputAudioMixerGroup = output;
            return voice;
        }
    }
}
