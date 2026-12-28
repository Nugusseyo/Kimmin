using UnityEngine;
using UnityEngine.Audio;

namespace Kimmin.Settings
{
    /// <summary>
    /// 저장된 설정을 엔진에 반영한다. 세팅 화면을 열지 않아도 적용되도록 항상 켜진 오브젝트에 둔다.
    /// </summary>
    public class SettingsApplier : MonoBehaviour
    {
        private const float SilentDb = -80f;

        [SerializeField] private AudioMixer mixer;

        private void OnEnable()
        {
            GameSettings.MasterVolume.Changed += ApplyMaster;
            GameSettings.MusicVolume.Changed += ApplyMusic;
            GameSettings.SfxVolume.Changed += ApplySfx;
            GameSettings.VoiceVolume.Changed += ApplyVoice;
            GameSettings.PlayInBackground.Changed += ApplyBackground;
            GameSettings.VSync.Changed += ApplyVSync;
        }

        private void OnDisable()
        {
            GameSettings.MasterVolume.Changed -= ApplyMaster;
            GameSettings.MusicVolume.Changed -= ApplyMusic;
            GameSettings.SfxVolume.Changed -= ApplySfx;
            GameSettings.VoiceVolume.Changed -= ApplyVoice;
            GameSettings.PlayInBackground.Changed -= ApplyBackground;
            GameSettings.VSync.Changed -= ApplyVSync;
            GameSettings.Save();
        }

        // 믹서 값은 Awake/OnEnable에서 넣으면 무시되므로 Start에서 넣는다
        private void Start()
        {
            ApplyMaster(GameSettings.MasterVolume.Value);
            ApplyMusic(GameSettings.MusicVolume.Value);
            ApplySfx(GameSettings.SfxVolume.Value);
            ApplyVoice(GameSettings.VoiceVolume.Value);
            ApplyBackground(GameSettings.PlayInBackground.Value);
            ApplyVSync(GameSettings.VSync.Value);
        }

        private void ApplyMaster(int value) => SetVolume("MasterVolume", value);
        private void ApplyMusic(int value) => SetVolume("MusicVolume", value);
        private void ApplySfx(int value) => SetVolume("SfxVolume", value);
        private void ApplyVoice(int value) => SetVolume("VoiceVolume", value);

        // 끄면 다른 창으로 갔을 때 게임이 멈추면서 소리도 함께 멎는다
        private static void ApplyBackground(int value) => Application.runInBackground = value != 0;
        private static void ApplyVSync(int value) => QualitySettings.vSyncCount = value;

        private void SetVolume(string parameter, int value)
        {
            float db = value <= 0 ? SilentDb : 20f * Mathf.Log10(value / 10f);
            if (!mixer.SetFloat(parameter, db))
                Debug.LogError($"[SettingsApplier] 믹서에 {parameter} 파라미터가 없다", this);
        }
    }
}
