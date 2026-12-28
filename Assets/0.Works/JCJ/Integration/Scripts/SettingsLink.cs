using Kimmin.Settings;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>설정 화면의 화면 흔들림과 데미지 숫자를 적 연출에 적용한다. 음량은 EnemySounds의 Output이 맡는다.</summary>
    public sealed class SettingsLink : MonoBehaviour
    {
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private HitFeedbackHud hitFeedback;

        private void OnEnable()
        {
            GameSettings.ScreenShake.Changed += OnChanged;
            GameSettings.DamageNumbers.Changed += OnChanged;
            Apply();
        }

        private void OnDisable()
        {
            GameSettings.ScreenShake.Changed -= OnChanged;
            GameSettings.DamageNumbers.Changed -= OnChanged;
        }

        private void OnChanged(int value) => Apply();

        private void Apply()
        {
            cameraShake.Scale = GameSettings.ScreenShakeScale;
            hitFeedback.ShowNumbers = GameSettings.DamageNumbers.IsOn;
        }
    }
}
