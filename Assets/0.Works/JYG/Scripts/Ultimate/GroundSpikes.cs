using System.Collections.Generic;
using JCJ;
using JYG.Items;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 발밑에서 부채꼴로 번져 나가며 차례로 솟았다가 들어가는 가시. 번지는 끝이 지나갈 때 부채꼴 안의 땅에 선 적을 한 번씩 찌른다.
    /// 몸만 찌르므로 약점은 부서지지 않고, 떠 있는 적은 맞지 않는다.
    /// </summary>
    public class GroundSpikes : MonoBehaviour
    {
        private struct Spike
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float Size;
            public float StartTime;
        }

        // 한 번에 그릴 수 있는 수. 이보다 많으면 나머지는 그리지 않는다.
        private const int MaxDrawn = 511;

        [Header("가시")]
        [Tooltip("바닥이 원점이고 위로 뻗은, 높이 1m의 가시")]
        [SerializeField] private Mesh mesh;
        [Tooltip("메시의 부분마다 입히는 재질. GPU Instancing을 켜야 한다")]
        [SerializeField] private Material[] materials;
        [Tooltip("한 줄에서 가시와 가시 사이의 거리(m)")]
        [SerializeField, Min(0.1f)] private float spacing = 1f;
        [Tooltip("가까운 가시의 높이와, 가장 멀리 뻗었을 때 끝에 솟는 가시의 높이(m)")]
        [SerializeField] private Vector2 height = new(0.6f, 1.3f);
        [Tooltip("적을 찌르는 가시의 높이. 적의 키에 대한 비율")]
        [SerializeField, Min(0f)] private float strikeHeight = 0.45f;
        [Tooltip("높이와 자리와 각도가 제각각 달라지는 정도")]
        [SerializeField, Range(0f, 1f)] private float randomness = 0.3f;
        [Tooltip("뻗어 나가는 쪽으로 기우는 각도")]
        [SerializeField, Range(0f, 60f)] private float lean = 22f;

        [Header("시간(초)")]
        [SerializeField, Min(0.01f)] private float riseTime = 0.09f;
        [SerializeField, Min(0f)] private float stayTime = 0.28f;
        [SerializeField, Min(0.01f)] private float sinkTime = 0.22f;

        [Header("흙먼지 (비워 두면 나지 않는다)")]
        [SerializeField] private ParticleSystem dust;

        private readonly List<Spike> _spikes = new();
        private readonly HashSet<Enemy> _struck = new();
        private readonly Matrix4x4[] _matrices = new Matrix4x4[MaxDrawn];
        private GroundSpikesDataSO _data;
        private float _damage;
        private float _reach;
        private float _front;
        private float _nextSpikeDistance;

        /// <summary>이 오브젝트가 있는 바닥에서 앞쪽으로 번지기 시작한다.</summary>
        /// <param name="reach">뻗는 거리(m)</param>
        /// <param name="damage">닿은 적마다 받는 피해</param>
        public void Init(GroundSpikesDataSO data, float reach, float damage)
        {
            _data = data;
            _reach = reach;
            _damage = damage;
            _front = _nextSpikeDistance = data.StartDistance;
        }

        private void Update()
        {
            _front = Mathf.Min(_reach, _front + _data.Speed * Time.deltaTime);
            for (; _nextSpikeDistance <= _front; _nextSpikeDistance += spacing) RaiseRows(_nextSpikeDistance);
            foreach (Enemy enemy in EnemyQuery.FindAll(IsReached)) Strike(enemy);

            Draw();
            if (_front >= _reach && _spikes.Count == 0) Destroy(gameObject);
        }

        /// <summary>줄마다 하나씩, 발밑에서 distance만큼 떨어진 곳에 솟게 한다.</summary>
        private void RaiseRows(float distance)
        {
            for (int row = 0; row < _data.Rows; row++)
            {
                float angle = _data.Rows > 1 ? ((float)row / (_data.Rows - 1) - 0.5f) * _data.FanAngle : 0f;
                Quaternion rotation = transform.rotation * Quaternion.Euler(0f, angle, 0f);
                Vector3 jitter = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * (randomness * spacing * 0.5f);
                float size = Mathf.Lerp(height.x, height.y, distance / _data.MaxReach);

                Raise(transform.position + rotation * (Vector3.forward * distance + jitter), rotation, size);
            }
        }

        private void Raise(Vector3 position, Quaternion rotation, float size)
        {
            Quaternion tilt = Quaternion.Euler(lean + Random.Range(-1f, 1f) * lean * randomness, 0f, Random.Range(-1f, 1f) * lean * randomness);
            _spikes.Add(new Spike
            {
                Position = position,
                Rotation = rotation * tilt * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                Size = size * Random.Range(1f - randomness, 1f + randomness),
                StartTime = Time.time
            });

            if (dust != null) dust.Emit(new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true }, 1);
        }

        private bool IsReached(Enemy enemy)
        {
            if (enemy.Data.HoverHeight > 0f || _struck.Contains(enemy)) return false;

            Vector3 offset = Quaternion.Inverse(transform.rotation) * (enemy.transform.position - transform.position);
            float distance = new Vector2(offset.x, offset.z).magnitude;
            float halfWidth = enemy.BodyWidth * 0.5f;
            if (distance - halfWidth > _front) return false;

            // 몸이 조금이라도 부채꼴에 걸치면 맞는다.
            float angle = Mathf.Atan2(Mathf.Abs(offset.x), offset.z) * Mathf.Rad2Deg;
            float bodyAngle = Mathf.Atan2(halfWidth, distance) * Mathf.Rad2Deg;
            return angle - bodyAngle <= _data.FanAngle * 0.5f;
        }

        // 줄과 줄 사이에 선 적도 발밑에서 솟은 가시에 찔리게 한다.
        private void Strike(Enemy enemy)
        {
            _struck.Add(enemy);

            Vector3 feet = enemy.transform.position;
            Vector3 direction = Vector3.ProjectOnPlane(feet - transform.position, Vector3.up).normalized;
            if (direction == Vector3.zero) direction = transform.forward;
            Raise(feet - direction * (enemy.BodyWidth * 0.5f), Quaternion.LookRotation(direction),
                (enemy.HeadPosition.y - feet.y) * strikeHeight);

            enemy.Health.TakeDamage(new DamageInfo(_damage, enemy.AttachPoint.position, direction));
        }

        private void Draw()
        {
            _spikes.RemoveAll(spike => Time.time - spike.StartTime >= riseTime + stayTime + sinkTime);

            int count = Mathf.Min(_spikes.Count, MaxDrawn);
            if (count == 0) return;

            for (int i = 0; i < count; i++)
            {
                Spike spike = _spikes[i];
                // 땅속에 묻혀 있다가 제 방향으로 밀려 올라온다.
                Vector3 buried = spike.Rotation * Vector3.up * (spike.Size * (GetRise(Time.time - spike.StartTime) - 1f));
                _matrices[i] = Matrix4x4.TRS(spike.Position + buried, spike.Rotation, Vector3.one * spike.Size);
            }

            for (int i = 0; i < materials.Length; i++)
                Graphics.RenderMeshInstanced(new RenderParams(materials[i])
                {
                    layer = gameObject.layer,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                    receiveShadows = true
                }, mesh, i, _matrices, count);
        }

        /// <summary>땅 위로 나온 비율. 조금 넘치게 솟았다가 자리를 잡고, 들어갈 때는 점점 빨라진다.</summary>
        private float GetRise(float time)
        {
            if (time < riseTime) return Mathf.Sin(time / riseTime * Mathf.PI * 0.6f) / Mathf.Sin(Mathf.PI * 0.6f);

            float sink = Mathf.Clamp01((time - riseTime - stayTime) / sinkTime);
            return 1f - sink * sink;
        }
    }
}
