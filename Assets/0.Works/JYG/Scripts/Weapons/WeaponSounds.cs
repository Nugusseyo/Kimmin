using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using UnityEngine;
using UnityEngine.Audio;

namespace JYG.Weapons
{
    /// <summary>무기를 쏘는 소리와 궁극기를 쓰는 소리를 낸다. 소리는 무기 프리팹과 궁극기 데이터에 넣는다.</summary>
    [RequireComponent(typeof(WeaponController), typeof(UltimateSkill))]
    public class WeaponSounds : MonoBehaviour
    {
        [Tooltip("비워 두면 믹서를 거치지 않는다")]
        [SerializeField] private AudioMixerGroup output;
        [Tooltip("한꺼번에 낼 수 있는 소리의 수")]
        [SerializeField, Min(1)] private int voiceCount = 8;

        private WeaponController _controller;
        private UltimateSkill _ultimateSkill;
        private SoundVoices _voices;

        private void Awake()
        {
            _controller = GetComponent<WeaponController>();
            _ultimateSkill = GetComponent<UltimateSkill>();
            _voices = new SoundVoices(voiceCount, CreateSource);
        }

        private void OnEnable()
        {
            _controller.WeaponFired += HandleFired;
            _ultimateSkill.Used += HandleUltimateUsed;
        }

        private void OnDisable()
        {
            _controller.WeaponFired -= HandleFired;
            _ultimateSkill.Used -= HandleUltimateUsed;
        }

        private void Update()
        {
            _voices.Tick(Time.unscaledDeltaTime);
        }

        private void HandleFired(Weapon weapon)
        {
            _voices.Play(weapon.FireSound);
        }

        private void HandleUltimateUsed(UltimateDataSO ultimate, float power)
        {
            foreach (UltimateSound sound in ultimate.Sounds)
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
