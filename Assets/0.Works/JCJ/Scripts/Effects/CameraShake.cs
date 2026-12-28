using UnityEngine;
using UnityEngine.Rendering;

namespace JCJ
{
    /// <summary>
    /// 카메라에 붙이면 EnemyEvents.GroundShaken에 맞춰 흔들린다.
    /// 그리는 동안만 움직였다가 되돌리므로 조준이나 다른 카메라 스크립트에 영향이 없다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField, Min(0)] private float maxOffset = 0.35f;
        [SerializeField, Min(0)] private float maxAngle = 1.2f;
        [SerializeField, Min(0.1f)] private float decay = 1.5f;
        [SerializeField, Min(0.1f)] private float frequency = 22f;

        private Camera target;
        private Vector3 savedPosition;
        private Quaternion savedRotation;
        private float trauma;
        private bool applied;

        /// <summary>흔들림 세기 배율. 설정 화면의 값을 넣는다. 0이면 흔들리지 않는다.</summary>
        public float Scale { get; set; } = 1f;

        private void Awake() => target = GetComponent<Camera>();

        private void OnEnable()
        {
            EnemyEvents.GroundShaken += OnGroundShaken;
            RenderPipelineManager.beginCameraRendering += OnBeginRendering;
            RenderPipelineManager.endCameraRendering += OnEndRendering;
        }

        private void OnDisable()
        {
            EnemyEvents.GroundShaken -= OnGroundShaken;
            RenderPipelineManager.beginCameraRendering -= OnBeginRendering;
            RenderPipelineManager.endCameraRendering -= OnEndRendering;
            Restore();
            trauma = 0f;
        }

        private void OnGroundShaken(GroundShakeInfo info) => trauma = Mathf.Clamp01(Mathf.Max(trauma, info.Strength));

        private void Update() => trauma = Mathf.Max(0f, trauma - decay * Time.deltaTime * Mathf.Max(0.3f, trauma));

        private void OnBeginRendering(ScriptableRenderContext context, Camera current)
        {
            if (current != target || trauma <= 0f || applied) return;
            applied = true;
            transform.GetLocalPositionAndRotation(out savedPosition, out savedRotation);
            var amount = trauma * trauma * Scale;
            var time = Time.time * frequency;
            var offset = new Vector3(Noise(0f, time), Noise(10f, time), 0f) * (maxOffset * amount);
            var angles = new Vector3(Noise(20f, time), Noise(30f, time), Noise(40f, time)) * (maxAngle * amount);
            transform.SetLocalPositionAndRotation(savedPosition + savedRotation * offset,
                savedRotation * Quaternion.Euler(angles));
        }

        private void OnEndRendering(ScriptableRenderContext context, Camera current)
        {
            if (current == target) Restore();
        }

        private void Restore()
        {
            if (!applied) return;
            applied = false;
            transform.SetLocalPositionAndRotation(savedPosition, savedRotation);
        }

        private static float Noise(float seed, float time) => Mathf.PerlinNoise(seed, time) * 2f - 1f;
    }
}
