using UnityEngine;

namespace JCJ
{
    /// <summary>제자리에서 돌고, 흔들리고, 고동치는 장식(기절 별, 제트팩 불꽃, 투사체).</summary>
    [DisallowMultipleComponent]
    public sealed class LoopMotion : MonoBehaviour
    {
        [Tooltip("축마다 1초에 도는 각도")]
        [SerializeField] internal Vector3 spin;
        [Tooltip("축마다 좌우로 흔들리는 각도")]
        [SerializeField] internal Vector3 swing;
        [Tooltip("축마다 커졌다 작아지는 비율")]
        [SerializeField] internal Vector3 pulse;
        [Tooltip("1초에 흔들리고 고동치는 횟수")]
        [SerializeField, Min(0)] internal float frequency = 1f;

        private Quaternion restRotation;
        private Vector3 restScale;
        private float time;

        private void Awake()
        {
            restRotation = transform.localRotation;
            restScale = transform.localScale;
        }

        private void Update()
        {
            time += Time.deltaTime;
            var wave = Mathf.Sin(time * frequency * Mathf.PI * 2f);
            transform.localRotation = restRotation * Quaternion.Euler(spin * time + swing * wave);
            transform.localScale = Vector3.Scale(restScale, Vector3.one + pulse * wave);
        }
    }
}
