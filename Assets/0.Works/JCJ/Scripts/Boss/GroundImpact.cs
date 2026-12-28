using UnityEngine;

namespace JCJ
{
    /// <summary>땅을 울리는 충격. 먼지를 뿌리고 EnemyEvents.GroundShaken을 알린다.</summary>
    [DisallowMultipleComponent]
    public sealed class GroundImpact : MonoBehaviour
    {
        [SerializeField] internal ParticleSystem dust;
        [SerializeField, Min(0)] private int dustCount = 44;
        [SerializeField, Min(0)] private float dustSpeed = 11f;
        [SerializeField, Min(0)] private float dustSize = 1.6f;

        /// <param name="strength">0~1. 1이 착지처럼 가장 센 충격</param>
        public void Play(Vector3 position, float strength)
        {
            EmitDust(position, strength);
            EnemyEvents.RaiseGroundShaken(new GroundShakeInfo(position, strength));
        }

        private void EmitDust(Vector3 position, float strength)
        {
            if (!dust) return;
            var count = Mathf.CeilToInt(dustCount * strength);
            for (var i = 0; i < count; i++)
            {
                var angle = (i + Random.value) / count * Mathf.PI * 2f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var speed = dustSpeed * strength * Random.Range(0.6f, 1.1f);
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = position + direction * (0.8f * strength),
                    velocity = direction * speed + Vector3.up * (speed * Random.Range(0.1f, 0.4f)),
                    startSize = dustSize * Mathf.Lerp(0.4f, 1f, strength) * Random.Range(0.5f, 1.1f),
                    startLifetime = Random.Range(0.5f, 1f),
                    rotation3D = Random.insideUnitSphere * 180f,
                }, 1);
            }
        }
    }
}
