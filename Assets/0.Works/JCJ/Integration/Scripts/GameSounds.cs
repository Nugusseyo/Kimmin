using JYG.Weapons;
using UnityEngine;
using UnityEngine.Audio;

namespace JCJ.Integration
{
    /// <summary>
    /// 무기, 바리케이드, 플레이어, 웨이브, 승패의 소리를 낸다. 씬에 하나만 둔다. 적의 소리는 EnemySounds가 맡고,
    /// 무기 프리팹에 든 발사음과 장전음, 궁극기의 소리는 JYG의 WeaponSounds가 맡는다.
    /// 재생은 시간 배율을 따르지 않아 게임이 멈춘 결과 화면에서도 끝까지 들린다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameSounds : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Min(1)] private int voiceCount = 8;

        [Header("듣는 대상")]
        [SerializeField] private PlayerControls controls;
        [SerializeField] private WeaponController weapons;
        [SerializeField] private WeaponUpgrades upgrades;
        [SerializeField] private SkillGauge gauge;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private BarricadeHealth barricade;
        [SerializeField] private SurvivalDirector director;

        [Header("무기")]
        [Tooltip("무기 프리팹에 발사음이 없을 때 쓰는 소리. 무기 번호 순서(0 강아지 대포, 1 고양이 연발, 2 딱따구리, 3 고슴도치, 4 벌, 5 스컹크)")]
        [SerializeField] private SoundCue[] shots;
        [SerializeField] private SoundCue blast;
        [SerializeField] private SoundCue laser;
        [SerializeField] private SoundCue swap;
        [Tooltip("장전 중이라 쏠 수 없거나 바리케이드가 없어 숨을 수 없을 때의 딸깍 소리")]
        [SerializeField] private SoundCue dryFire;
        [SerializeField] private SoundCue reloadStart;
        [SerializeField] private SoundCue reloadEnd;

        [Header("방어")]
        [SerializeField] private SoundCue barricadeHit;
        [SerializeField] private SoundCue barricadeBreak;
        [SerializeField] private SoundCue playerHit;
        [SerializeField] private SoundCue playerDown;
        [Tooltip("쓰러지는 소리를 늦추는 시간(초). 소리 속의 쿵이 몸이 바닥에 닿는 때와 맞게 한다")]
        [SerializeField, Min(0)] private float playerDownDelay = 0.4f;

        [Header("진행")]
        [SerializeField] private SoundCue waveStart;
        [SerializeField] private SoundCue cleared;
        [SerializeField] private SoundCue failed;
        [Tooltip("실패 멜로디를 늦추는 시간(초). 결과 화면이 뜨는 때(ResultScreen의 Delay)에 맞춘다")]
        [SerializeField, Min(0)] private float failedDelay = 2f;

        private SoundVoices voices;
        private Weapon heldWeapon;
        private bool wasReloading;
        private float lastGauge;
        private float lastHealth = float.MaxValue;

        private void Awake() => voices = new SoundVoices(voiceCount, CreateSource);

        private void OnEnable()
        {
            controls.Fired += OnFired;
            controls.DryFired += OnDryFired;
            controls.CoverDenied += OnDryFired;
            weapons.Changed += OnWeaponsChanged;
            gauge.Changed += OnGaugeChanged;
            player.Changed += OnPlayerChanged;
            barricade.Damaged += OnBarricadeDamaged;
            director.WaveChanged += OnWaveChanged;
            director.Cleared += OnCleared;
            director.Failed += OnFailed;
        }

        private void OnDisable()
        {
            controls.Fired -= OnFired;
            controls.DryFired -= OnDryFired;
            controls.CoverDenied -= OnDryFired;
            weapons.Changed -= OnWeaponsChanged;
            gauge.Changed -= OnGaugeChanged;
            player.Changed -= OnPlayerChanged;
            barricade.Damaged -= OnBarricadeDamaged;
            director.WaveChanged -= OnWaveChanged;
            director.Cleared -= OnCleared;
            director.Failed -= OnFailed;
        }

        private void Update() => voices.Tick(Time.unscaledDeltaTime);

        /// <summary>대포알이 터질 때 ShotEffects가 부른다.</summary>
        internal void PlayBlast() => Play(blast);

        private void OnFired(Weapon weapon)
        {
            if (weapon.FireSound.IsEmpty) Play(shots[upgrades.NumberOf(weapon)]);
        }

        private void OnDryFired() => Play(dryFire);

        // 탄약이 줄 때도, 무기를 바꾸는 도중에도 불리므로 앞의 상태와 비교해 소리 낼 변화만 고른다.
        private void OnWeaponsChanged()
        {
            var weapon = weapons.CurrentWeapon;
            if (!weapon)
            {
                heldWeapon = null;
                wasReloading = false;
                return;
            }
            if (weapon != heldWeapon)
            {
                // 시작할 때 첫 무기를 드는 것은 교체가 아니다.
                if (heldWeapon) Play(swap);
                heldWeapon = weapon;
            }
            else if (weapon.IsReloading && !wasReloading)
            {
                if (weapon.ReloadSound.IsEmpty) Play(reloadStart);
            }
            // 무기를 바꾸면 장전이 취소되는데, 그때는 탄약이 차 있지 않다.
            else if (!weapon.IsReloading && wasReloading && weapon.CurrentAmmo >= weapon.MagazineSize) Play(reloadEnd);
            wasReloading = weapon.IsReloading;
        }

        // 게이지는 우클릭 스킬을 쓸 때만 0으로 떨어진다. 궁극기의 소리는 궁극기 데이터(JYG)에 있으므로 레이저만 여기서 낸다.
        private void OnGaugeChanged()
        {
            if (gauge.Current <= 0f && lastGauge > 0f && !weapons.CurrentWeapon.Ultimate) Play(laser);
            lastGauge = gauge.Current;
        }

        private void OnPlayerChanged()
        {
            if (player.Current < lastHealth)
            {
                Play(playerHit);
                if (!player.IsAlive) Play(playerDown, playerDownDelay);
            }
            lastHealth = player.Current;
        }

        private void OnBarricadeDamaged() => Play(barricade.IsAlive ? barricadeHit : barricadeBreak);
        private void OnWaveChanged(int wave) => Play(waveStart);
        private void OnCleared() => Play(cleared);
        private void OnFailed() => Play(failed, failedDelay);

        private void Play(SoundCue cue, float delay = 0f) => voices.Play(cue, delay: delay);

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = output;
            return source;
        }
    }
}
