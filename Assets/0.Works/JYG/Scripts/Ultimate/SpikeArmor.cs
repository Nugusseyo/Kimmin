using System.Collections.Generic;
using System.Linq;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 고슴도치의 궁극기가 이어지는 동안 캐릭터의 옷에 돋는 가시. 끝나기 직전에는 들썩여서 알려 주고, 때린 적에게는 가시 하나가 날아가 꽂힌다.
    /// 무적과 피해는 SpikeGun이 정하고, 여기서는 보여 주기만 한다.
    /// </summary>
    // 뼈의 위치가 모두 정해진 뒤에 그려야 하므로 CharacterWeaponIK보다 늦게 실행한다.
    [DefaultExecutionOrder(100)]
    public class SpikeArmor : MonoBehaviour
    {
        private struct Spike
        {
            public Transform Bone;
            // 뼈를 기준으로 한 뿌리의 위치와 뻗는 방향
            public Vector3 Position;
            public Vector3 Direction;
            public float Size;
            // 다른 가시보다 늦게 돋는 정도(0~1)
            public float Lag;
        }

        private struct Dart
        {
            public Enemy Target;
            public Vector3 Start;
            public float StartTime;
        }

        // 한꺼번에 돋지 않고 차례로 돋는 정도. 0이면 모두 함께 돋는다.
        private const float Stagger = 0.5f;

        [SerializeField] private WeaponController weaponController;
        [SerializeField] private SkinnedMeshRenderer body;
        [Tooltip("가시가 돋는 부분의 재질 번호. Body의 Materials에서 몇 번째인지 적는다")]
        [SerializeField, Min(0)] private int clothIndex;

        [Header("가시")]
        [Tooltip("바닥이 원점이고 위로 뻗은, 높이 1m의 가시")]
        [SerializeField] private Mesh mesh;
        [Tooltip("메시의 부분마다 입히는 재질. GPU Instancing을 켜야 한다")]
        [SerializeField] private Material[] materials;
        [SerializeField, Range(1, 200)] private int count = 40;
        [Tooltip("가장 짧은 가시와 가장 긴 가시의 길이(m)")]
        [SerializeField] private Vector2 length = new(0.16f, 0.26f);
        [Tooltip("길이에 대한 굵기의 배율. 1이면 메시의 모양 그대로다")]
        [SerializeField, Min(0.1f)] private float thickness = 1f;
        [Tooltip("표면에서 곧게 뻗지 않고 위로 치켜든 정도")]
        [SerializeField, Min(0f)] private float lift = 0.35f;

        [Header("움직임")]
        [Tooltip("다 돋거나 다 들어가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float growTime = 0.25f;
        [Tooltip("맞았을 때 길어지는 비율")]
        [SerializeField, Min(0f)] private float bristle = 0.5f;
        [Tooltip("길어졌다가 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float bristleTime = 0.25f;
        [Tooltip("끝나기 이만큼 전부터 들썩인다(초)")]
        [SerializeField, Min(0f)] private float warnTime = 2f;
        [Tooltip("1초에 들썩이는 횟수")]
        [SerializeField, Min(0f)] private float warnRate = 4f;

        [Header("때린 적에게 날아가는 가시")]
        [SerializeField, Min(0f)] private float dartLength = 0.6f;
        [Tooltip("길이에 대한 굵기의 배율. 뒤에서 보면 뿌리가 보이므로 몸의 가시보다 가늘게 한다")]
        [SerializeField, Min(0.1f)] private float dartThickness = 0.45f;
        [Tooltip("적에게 닿을 때까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float dartTime = 0.12f;

        private readonly List<Dart> _darts = new();
        private readonly Matrix4x4[] _matrices = new Matrix4x4[SpikeDrawer.MaxCount];
        private Spike[] _spikes;
        private SpikeGun _gun;
        private float _growth;
        private float _bristle;

        // 무기는 WeaponController의 Awake에서 만들어진다.
        private void Start()
        {
            _gun = weaponController.Weapons.OfType<SpikeGun>().FirstOrDefault();
            if (_gun == null || !body.sharedMesh.isReadable)
            {
                enabled = false;
                return;
            }

            _spikes = PlaceSpikes(body.sharedMesh);
            _gun.Countered += OnCountered;
        }

        private void OnDestroy()
        {
            if (_gun != null) _gun.Countered -= OnCountered;
        }

        private void OnCountered(Enemy enemy)
        {
            _bristle = 1f;
            _darts.Add(new Dart { Target = enemy, Start = body.bounds.center, StartTime = Time.time });
        }

        private void LateUpdate()
        {
            _growth = Mathf.MoveTowards(_growth, _gun.IsUltimateActive ? 1f : 0f, Time.deltaTime / growTime);
            _bristle = Mathf.MoveTowards(_bristle, 0f, Time.deltaTime / bristleTime);
            if (_growth <= 0f && _darts.Count == 0) return;

            _darts.RemoveAll(dart => dart.Target == null || Time.time - dart.StartTime >= dartTime);

            int drawn = 0;
            if (_growth > 0f)
                foreach (Spike spike in _spikes) _matrices[drawn++] = GetMatrix(spike);
            foreach (Dart dart in _darts.Take(_matrices.Length - drawn)) _matrices[drawn++] = GetMatrix(dart);
            SpikeDrawer.Draw(mesh, materials, _matrices, drawn, gameObject.layer);
        }

        private Matrix4x4 GetMatrix(Spike spike)
        {
            Matrix4x4 bone = spike.Bone.localToWorldMatrix;
            Vector3 direction = bone.MultiplyVector(spike.Direction).normalized + Vector3.up * lift;
            float grown = EaseOutBack(Mathf.Clamp01(_growth * (1f + Stagger) - spike.Lag * Stagger));
            float size = spike.Size * grown * (1f + bristle * _bristle) * GetWarning(spike.Lag);
            return GetMatrix(bone.MultiplyPoint3x4(spike.Position), direction, size, size * thickness);
        }

        private Matrix4x4 GetMatrix(Dart dart)
        {
            Vector3 end = dart.Target.AttachPoint.position;
            Vector3 position = Vector3.Lerp(dart.Start, end, (Time.time - dart.StartTime) / dartTime);
            return GetMatrix(position, end - dart.Start, dartLength, dartLength * dartThickness);
        }

        private static Matrix4x4 GetMatrix(Vector3 position, Vector3 direction, float size, float width) =>
            Matrix4x4.TRS(position, Quaternion.FromToRotation(Vector3.up, direction), new Vector3(width, size, width));

        /// <summary>끝나기 직전에 가시마다 엇갈려 들썩이는 크기.</summary>
        private float GetWarning(float lag)
        {
            if (!_gun.IsUltimateActive || _gun.UltimateTime > warnTime) return 1f;
            return 0.7f + 0.3f * Mathf.Cos((_gun.UltimateTime * warnRate + lag * 0.5f) * 2f * Mathf.PI);
        }

        // 조금 넘치게 자랐다가 제 크기로 돌아온다.
        private static float EaseOutBack(float ratio)
        {
            const float Overshoot = 1.7f;
            float left = ratio - 1f;
            return ratio <= 0f ? 0f : 1f + left * left * ((Overshoot + 1f) * left + Overshoot);
        }

        /// <summary>옷의 표면에서 서로 멀리 떨어진 곳을 차례로 골라 가시가 돋을 자리를 정한다.</summary>
        private Spike[] PlaceSpikes(Mesh source)
        {
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            BoneWeight[] weights = source.boneWeights;
            Matrix4x4[] bindPoses = source.bindposes;
            Transform[] bones = body.bones;

            // 옷의 안쪽 면은 뼈를 향하므로 뺀다.
            int[] places = source.GetIndices(clothIndex).Distinct()
                .Where(i => Vector3.Dot(ToBone(i).MultiplyVector(normals[i]), ToBone(i).MultiplyPoint3x4(vertices[i])) > 0f).ToArray();
            float[] distances = places.Select(_ => float.MaxValue).ToArray();

            var spikes = new Spike[Mathf.Min(count, places.Length)];
            int next = 0;
            for (int i = 0; i < spikes.Length; i++)
            {
                int place = places[next];
                spikes[i] = new Spike
                {
                    Bone = bones[weights[place].boneIndex0],
                    Position = ToBone(place).MultiplyPoint3x4(vertices[place]),
                    Direction = ToBone(place).MultiplyVector(normals[place]),
                    Size = Random.Range(length.x, length.y),
                    Lag = Random.value
                };

                for (int k = 0; k < places.Length; k++)
                    distances[k] = Mathf.Min(distances[k], (vertices[places[k]] - vertices[place]).sqrMagnitude);
                next = System.Array.IndexOf(distances, distances.Max());
            }
            return spikes;

            Matrix4x4 ToBone(int vertex) => bindPoses[weights[vertex].boneIndex0];
        }
    }
}
