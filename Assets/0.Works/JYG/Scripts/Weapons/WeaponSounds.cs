using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using UnityEngine;
using UnityEngine.Audio;

namespace JYG.Weapons
{
    /// <summary>무기를 쏘고 장전하는 소리와 궁극기를 쓰는 소리를 낸다. 소리는 무기 프리팹과 궁극기 데이터에 넣는다.</summary>
    [RequireComponent(typeof(WeaponController), typeof(UltimateSkill), typeof(PlayerHealth))]
    public class WeaponSounds : MonoBehaviour
    {
        // 다음 발이 몇 프레임 늦어도 되풀이하는 발사음이 끊기지 않게 한다.
        private const float LoopGraceTime = 0.05f;

        [Tooltip("비워 두면 믹서를 거치지 않는다")]
        [SerializeField] private AudioMixerGroup output;
        [Tooltip("한꺼번에 낼 수 있는 소리의 수")]
        [SerializeField, Min(1)] private int voiceCount = 8;
        [Tooltip("되풀이하는 발사음(스컹크)과 힘을 모으는 소리(벌)가 멈춘 뒤 서서히 작아지다가 끊길 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float loopFadeTime = 0.4f;
        [Tooltip("딱따구리가 적에게 붙어 쫄 때마다 나는 소리. 여러 마리가 함께 쪼아도 겹치는 수를 여기서 막는다")]
        [SerializeField] private SoundCue peck = new();
        [Tooltip("고양이의 궁극기로 온 길고양이가 쏠 때마다 나는 소리")]
        [SerializeField] private SoundCue helperCatFire = new();

        private WeaponController _controller;
        private UltimateSkill _ultimateSkill;
        private PlayerHealth _health;
        private SoundVoices _voices;
        private SoundVoice _loop;
        private float _loopEndTime;
        private SoundVoice _charge;
        private IChargeSound _chargingWeapon;

        private void Awake()
        {
            _controller = GetComponent<WeaponController>();
            _ultimateSkill = GetComponent<UltimateSkill>();
            _health = GetComponent<PlayerHealth>();
            _voices = new SoundVoices(voiceCount, CreateSource);
        }

        private void OnEnable()
        {
            _controller.WeaponFired += HandleFired;
            _controller.WeaponReloadStarted += HandleReloadStarted;
            _ultimateSkill.Used += HandleUltimateUsed;
            PeckingBird.Pecked += HandlePecked;
            HelperCat.Fired += HandleHelperCatFired;
        }

        private void OnDisable()
        {
            _controller.WeaponFired -= HandleFired;
            _controller.WeaponReloadStarted -= HandleReloadStarted;
            _ultimateSkill.Used -= HandleUltimateUsed;
            PeckingBird.Pecked -= HandlePecked;
            HelperCat.Fired -= HandleHelperCatFired;
        }

        private void Update()
        {
            // 게임이 멈추면 Time.time도 멈추므로 따로 확인한다.
            if (IsLooping() && (Time.time >= _loopEndTime || Time.timeScale == 0f)) _loop.FadeOut(loopFadeTime);
            UpdateCharge();
            _voices.Tick(Time.unscaledDeltaTime);
        }

        private void HandleFired(Weapon weapon)
        {
            if (weapon.LoopFireSound) KeepLoop(weapon);
            else _voices.Play(weapon.FireSound);
        }

        private void KeepLoop(Weapon weapon)
        {
            _loopEndTime = Time.time + weapon.FireInterval + LoopGraceTime;
            // 작아지는 중에 다시 쏘면 이어서 내고, 끝났거나 더 중요한 소리에 자리를 내줬으면 새로 낸다.
            if (IsLooping() && _loop.Cue == weapon.FireSound) _loop.Resume();
            else _loop = _voices.Play(weapon.FireSound, isLoop: true);
        }

        private bool IsLooping() => _loop != null && _loop.IsPlaying && _loop.Source.loop;

        // 모으기 시작하면 한 번 내고, 쏘거나 그만두거나 게임이 멈추면 끊는다.
        private void UpdateCharge()
        {
            IChargeSound weapon = _controller.CurrentWeapon as IChargeSound;
            if (weapon is not { IsCharging: true }) weapon = null;

            if (weapon != _chargingWeapon || Time.timeScale == 0f) StopCharge();
            if (weapon != null && weapon != _chargingWeapon) _charge = _voices.Play(weapon.ChargeSound);
            _chargingWeapon = weapon;
        }

        private void StopCharge()
        {
            // 소리가 먼저 끝났으면 그 자리는 이미 다른 소리가 쓰고 있을 수 있다.
            if (_charge != null && _charge.IsPlaying && _charge.Cue == _chargingWeapon?.ChargeSound) _charge.FadeOut(loopFadeTime);
            _charge = null;
        }

        private void HandleReloadStarted(Weapon weapon)
        {
            if (weapon == _controller.CurrentWeapon) _voices.Play(weapon.ReloadSound);
        }

        private void HandlePecked()
        {
            _voices.Play(peck);
        }

        private void HandleHelperCatFired()
        {
            _voices.Play(helperCatFire);
        }

        private void HandleUltimateUsed(UltimateDataSO ultimate, float power)
        {
            HealthCondition health = _health.Ratio >= ultimate.HealthLine ? HealthCondition.High : HealthCondition.Low;
            foreach (UltimateSound sound in ultimate.Sounds)
                if (sound.Health == HealthCondition.Any || sound.Health == health)
                    PlayDelayedAsync(sound, destroyCancellationToken).Forget();
        }

        private async UniTaskVoid PlayDelayedAsync(UltimateSound sound, CancellationToken token)
        {
            if (sound.Delay > 0f)
            {
                bool isCanceled = await UniTask.WaitForSeconds(sound.Delay, cancellationToken: token)
                    .SuppressCancellationThrow();
                if (isCanceled) return;
            }

            _voices.Play(sound.Cue);
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = output;
            return source;
        }
    }
}
