using UnityEngine;
using UnityEngine.Audio;

namespace JCJ
{
    /// <summary>
    /// EnemyEvents를 듣고 효과음을 낸다. 씬에 하나만 둔다.
    /// 소리가 많으면 덜 중요한 것부터 작아지거나 나지 않는다. 중요도는 SoundCue마다 정한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySounds : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] private float masterVolume = 1f;
        [Tooltip("비워두면 믹서를 거치지 않는다")]
        [SerializeField] internal AudioMixerGroup output;
        [SerializeField, Min(1)] private int voiceCount = 12;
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

        private SoundVoices voices;
        // 보스의 말은 겹치지 않고 새 말이 앞의 말을 끊는다. 쓰러지면 바로 멈춘다.
        private SoundVoice bossVoice;
        // 모으는 소리는 몇 초 이어지므로 따로 두어, 그동안의 외침이 끊지 않고 모으기가 끝날 때 함께 멈춘다.
        private SoundVoice chargeVoice;
        private Enemy boss;
        private BossController bossAttack;
        private bool chargeFitted;
        private bool paused;

        private void Awake()
        {
            voices = new SoundVoices(voiceCount, () => CreateSource("Voice"));
            bossVoice = new SoundVoice(CreateSource("Boss Voice"));
            // 보스가 모으는 소리는 슬로우 모션 중에도 절정이 발사에 맞아야 한다.
            chargeVoice = new SoundVoice(CreateSource("Charge Voice")) { FollowsTime = true };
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
            EnemyEvents.LastWordsSaid += OnLastWordsSaid;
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
            EnemyEvents.LastWordsSaid -= OnLastWordsSaid;
        }

        private void Update()
        {
            PauseWithGame();
            voices.Tick(Time.unscaledDeltaTime);
            bossVoice.Tick(Time.unscaledDeltaTime);
            chargeVoice.Tick(Time.unscaledDeltaTime);
            // 보스가 모으다 말고 물러나거나 환호하면 따로 알림이 없다.
            if (!boss || boss.State != EnemyState.Attacking) chargeVoice.Stop();
            else if (!chargeFitted && chargeVoice.IsPlaying) FitCharge(Time.deltaTime);
        }

        // 상점이나 설정이 시간을 멈춘 동안 긴 소리가 혼자 끝까지 나가지 않게 한다.
        private void PauseWithGame()
        {
            if (paused == (Time.timeScale == 0f)) return;
            paused = !paused;
            voices.SetPaused(paused);
            SetPaused(bossVoice.Source);
            SetPaused(chargeVoice.Source);
        }

        private void SetPaused(AudioSource source)
        {
            if (paused) source.Pause();
            else source.UnPause();
        }

        // 분노하면 모으는 시간이 짧아진다. 첫 프레임에 줄어든 비율로 전체 시간을 셈해, 소리의 절정을 발사에 맞춘다.
        private void FitCharge(float deltaTime)
        {
            var passed = 1f - bossAttack.CastRatio;
            if (passed is <= 0f or >= 1f) return;
            chargeFitted = true;
            chargeVoice.SetPitch(chargeVoice.Source.clip.length * passed / deltaTime);
        }

        private void OnSpawned(EnemySpawnedInfo info)
        {
            if (info.Enemy.Data.IsBoss)
            {
                boss = info.Enemy;
                bossAttack = boss.GetComponent<BossController>();
                // 미리 알리지 않고, 화면의 띠와 함께 나타나는 순간에 울린다.
                Play(bossWarning, info.Position);
            }
            else if (info.Enemy.IsElite) Play(eliteSpawn, info.Position);
        }

        private void OnGroundShaken(GroundShakeInfo info)
        {
            switch (info.Kind)
            {
                case GroundShakeKind.Step: Play(footstep, info.Position); break;
                case GroundShakeKind.Impact: Play(land, info.Position); break;
                case GroundShakeKind.Blast: Play(chargeBlast, info.Position); break;
            }
        }

        private void OnBossMoment(BossMomentInfo info)
        {
            switch (info.Moment)
            {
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

        private void OnBodyHit(BodyHitInfo info) => 
            Play(info.Blocked || info.ShieldBroken ? shieldHit : bodyHit, info.Position);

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

        // 말풍선에 뜬 말과 같은 목소리를 낸다.
        private void OnLastWordsSaid(LastWordsInfo info) => Play(info.Data.LastWordsVoice, info.Position, info.Line);

        /// <param name="index">낼 클립. 음수면 알아서 고른다</param>
        private void Play(SoundCue cue, Vector3 position, int index = -1)
        {
            var voice = voices.Play(cue, masterVolume, index: index);
            if (voice != null) voice.Source.transform.position = position;
        }

        private void Speak(SoundCue cue, Vector3 position) => PlayOn(bossVoice, cue, position);

        private void PlayOn(SoundVoice voice, SoundCue cue, Vector3 position)
        {
            if (!cue.TryNext(Time.unscaledTime, out var clip, out var pitch)) return;
            voice.Source.transform.position = position;
            voice.Play(cue, clip, pitch, masterVolume, 0f);
        }

        private AudioSource CreateSource(string sourceName)
        {
            var source = new GameObject(sourceName).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.spatialBlend = spatialBlend;
            source.minDistance = fullVolumeDistance;
            source.maxDistance = fullVolumeDistance * 10f;
            source.outputAudioMixerGroup = output;
            return source;
        }
    }
}
