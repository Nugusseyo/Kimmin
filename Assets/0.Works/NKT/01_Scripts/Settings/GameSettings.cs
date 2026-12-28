using UnityEngine;

namespace Kimmin.Settings
{
    /// <summary>
    /// 게임 설정 값 모음. 어디서든 읽을 수 있고, 바뀌는 순간이 필요하면 각 값의 Changed를 구독한다.
    /// 예) shake *= GameSettings.ScreenShakeScale;
    /// </summary>
    public static class GameSettings
    {
        // 소리 0~10
        public static readonly SettingValue MasterVolume = new("settings.volume.master", 8, 0, 10);
        public static readonly SettingValue MusicVolume = new("settings.volume.music", 7, 0, 10);
        public static readonly SettingValue SfxVolume = new("settings.volume.sfx", 8, 0, 10);
        public static readonly SettingValue VoiceVolume = new("settings.volume.voice", 8, 0, 10);
        public static readonly SettingValue PlayInBackground = new("settings.sound.background", 0, 0, 1);

        // 화면. 화면 모드와 해상도는 유니티 플레이어가 스스로 기억하므로 여기서 저장하지 않는다
        public static readonly SettingValue ScreenShake = new("settings.display.shake", 10, 0, 10);
        public static readonly SettingValue DamageNumbers = new("settings.display.damage", 1, 0, 1);
        public static readonly SettingValue VSync = new("settings.display.vsync", 1, 0, 1);

        // 조작. 감도는 5가 1배
        public static readonly SettingValue MouseSensitivity = new("settings.control.mouse", 5, 1, 10);
        public static readonly SettingValue AimSensitivity = new("settings.control.aim", 5, 1, 10);
        public static readonly SettingValue InvertY = new("settings.control.inverty", 0, 0, 1);

        public static float ScreenShakeScale => ScreenShake.Value / 10f;
        public static float MouseSensitivityScale => MouseSensitivity.Value / 5f;
        public static float AimSensitivityScale => AimSensitivity.Value / 5f;

        public static void Save() => PlayerPrefs.Save();
    }
}
