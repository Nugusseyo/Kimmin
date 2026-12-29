using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>폭주하는 동안 스컹크의 몸을 부풀려 떨게 하고, 몸에서 가스가 새어 나오게 하고, 뿜는 가스를 짙게 한다.</summary>
    [RequireComponent(typeof(Flamethrower))]
    public class RampageEffect : MonoBehaviour
    {
        [Header("몸")]
        [Tooltip("부풀릴 몸. 손잡이가 이 안에 있어야 손이 부푼 몸을 따라간다")]
        [SerializeField] private Transform body;
        [Tooltip("부풀었을 때의 크기")]
        [SerializeField, Min(1f)] private float swellScale = 1.35f;
        [Tooltip("부푼 채로 커졌다 작아졌다 하는 폭")]
        [SerializeField, Min(0f)] private float pulseScale = 0.05f;
        [Tooltip("1초에 커졌다 작아지는 횟수")]
        [SerializeField, Min(0f)] private float pulseRate = 3f;
        [Tooltip("부들부들 떠는 각도")]
        [SerializeField, Min(0f)] private float shakeAngle = 2f;
        [Tooltip("부푸는 빠르기. 클수록 빨리 부푼다")]
        [SerializeField, Min(0f)] private float swellSpeed = 12f;

        [Header("가스")]
        [Tooltip("몸에서 새어 나오는 가스")]
        [SerializeField] private ParticleSystem leak;
        [Tooltip("앞으로 뿜는 가스")]
        [SerializeField] private ParticleSystem flame;
        [Tooltip("앞으로 뿜는 가스의 양에 곱하는 배율")]
        [SerializeField, Min(1f)] private float flameDensity = 2f;
        [Tooltip("앞으로 뿜는 가스 방울의 크기에 곱하는 배율")]
        [SerializeField, Min(1f)] private float flameSize = 1.4f;

        private Flamethrower _flamethrower;
        private float _flameRate;
        private ParticleSystem.MinMaxCurve _flameStartSize;
        private float _swell;

        private void Awake()
        {
            _flamethrower = GetComponent<Flamethrower>();
            _flameRate = flame.emission.rateOverTime.constant;
            _flameStartSize = flame.main.startSize;
        }

        // 보관했다가 다시 꺼내면 처음부터 다시 부푼다. 그사이 폭주가 끝났으면 부풀지 않은 채로 나온다.
        private void OnEnable()
        {
            _swell = 1f;
            Update();
        }

        private void Update()
        {
            bool isRampaging = _flamethrower.IsRampaging;
            UpdateBody(isRampaging);
            UpdateGas(isRampaging);
        }

        private void UpdateBody(bool isRampaging)
        {
            float pulse = Mathf.Sin(Time.time * pulseRate * 2f * Mathf.PI) * pulseScale;
            float target = isRampaging ? swellScale + pulse : 1f;
            _swell = Mathf.Lerp(_swell, target, 1f - Mathf.Exp(-swellSpeed * Time.deltaTime));

            body.localScale = Vector3.one * _swell;
            body.localRotation = isRampaging ? Quaternion.Euler(Random.insideUnitSphere * shakeAngle) : Quaternion.identity;
        }

        private void UpdateGas(bool isRampaging)
        {
            ParticleSystem.EmissionModule leakEmission = leak.emission;
            leakEmission.enabled = isRampaging;

            ParticleSystem.EmissionModule flameEmission = flame.emission;
            flameEmission.rateOverTime = _flameRate * (isRampaging ? flameDensity : 1f);

            float size = isRampaging ? flameSize : 1f;
            ParticleSystem.MainModule main = flame.main;
            main.startSize = new ParticleSystem.MinMaxCurve(_flameStartSize.constantMin * size, _flameStartSize.constantMax * size);
        }
    }
}
