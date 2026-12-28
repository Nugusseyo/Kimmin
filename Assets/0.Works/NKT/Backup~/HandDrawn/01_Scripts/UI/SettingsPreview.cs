using System;
using DG.Tweening;
using Kimmin.Settings;
using UnityEngine;

namespace Kimmin.UI
{
    /// <summary>설정을 바꾸는 순간 그 세기를 바로 들려주고 보여준다.</summary>
    public class SettingsPreview : MonoBehaviour
    {
        [Serializable]
        public class Sound
        {
            [Tooltip("출력은 GameMixer의 해당 그룹")] public AudioSource source;
            [Tooltip("이 시간(초) 안에 또 바뀌면 끊지 않고 기다렸다가 한 번만 낸다")] public float interval = 0.09f;
            [NonSerialized] public bool waiting;
            [NonSerialized] public float readyAt;
        }

        // 믹서 음량은 조금 늦게 바뀐다. 바로 내면 짧은 소리는 바꾸기 전 음량으로 들린다
        private const float MixerDelay = 0.08f;

        [SerializeField] private Sound master;
        [SerializeField] private Sound music;
        [SerializeField] private Sound sfx;

        [Header("흔들림")]
        [SerializeField] private RectTransform shakeTarget;
        [SerializeField, Tooltip("흔들림 100일 때의 세기(px)")] private float shakeStrength = 40f;
        [SerializeField] private float shakeTime = 0.4f;

        public void PlayMaster() => Request(master);
        public void PlayMusic() => Request(music);
        public void PlaySfx() => Request(sfx);

        public void PlayShake()
        {
            StopShake();
            float strength = shakeStrength * GameSettings.ScreenShakeScale;
            if (strength <= 0f) return;
            shakeTarget.DOShakeAnchorPos(shakeTime, strength, 28).SetUpdate(true).SetLink(shakeTarget.gameObject);
        }

        public void StopShake() => shakeTarget.DOKill(true);

        public void StopAll()
        {
            StopShake();
            Stop(master);
            Stop(music);
            Stop(sfx);
        }

        private static void Request(Sound sound)
        {
            if (sound.waiting) return;
            sound.waiting = true;
            sound.readyAt = Mathf.Max(sound.readyAt, Time.unscaledTime + MixerDelay);
        }

        private void Update()
        {
            Tick(master);
            Tick(music);
            Tick(sfx);
        }

        private static void Tick(Sound sound)
        {
            if (!sound.waiting || Time.unscaledTime < sound.readyAt) return;
            sound.waiting = false;
            sound.readyAt = Time.unscaledTime + sound.interval;
            sound.source.Play();
        }

        private static void Stop(Sound sound)
        {
            sound.waiting = false;
            if (sound.source) sound.source.Stop();
        }
    }
}
