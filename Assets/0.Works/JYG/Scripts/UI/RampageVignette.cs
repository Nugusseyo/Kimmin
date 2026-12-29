using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    /// <summary>폭주하는 스컹크를 들고 있는 동안 화면 가장자리를 물들인다.</summary>
    [RequireComponent(typeof(Image))]
    public class RampageVignette : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [Tooltip("가장 짙을 때의 투명도")]
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.5f;
        [Tooltip("일렁이며 옅어지는 정도. 0이면 일렁이지 않는다")]
        [SerializeField, Range(0f, 1f)] private float pulse = 0.3f;
        [Tooltip("1초에 일렁이는 횟수")]
        [SerializeField, Min(0f)] private float pulseRate = 1f;
        [Tooltip("나타나고 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float fadeTime = 0.3f;

        private Image _image;
        private float _visibility;

        private void Awake()
        {
            _image = GetComponent<Image>();
        }

        private void LateUpdate()
        {
            bool isRampaging = weaponController.CurrentWeapon is Flamethrower { IsRampaging: true };
            _visibility = Mathf.MoveTowards(_visibility, isRampaging ? 1f : 0f, Time.deltaTime / fadeTime);

            // 보이지 않는 동안에도 화면 전체를 그리는 비용이 들지 않게 한다.
            _image.enabled = _visibility > 0f;

            float wave = 1f - pulse * Mathf.PingPong(Time.time * pulseRate * 2f, 1f);
            Color color = _image.color;
            color.a = maxAlpha * wave * _visibility;
            _image.color = color;
        }
    }
}
