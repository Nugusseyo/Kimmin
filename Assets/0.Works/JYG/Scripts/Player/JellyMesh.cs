using System;
using System.Collections.Generic;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 캐릭터의 표면을 젤리처럼 일렁이게 한다. 쏠 때마다 물결이 가슴에서 온몸으로 번지고, 꼬리나 배처럼 튀어나온 부위는 몸보다 늦게 따라온다.
    /// 재질을 바꾸지 않도록, 시작할 때 메시 복사본에 블렌드셰이프를 만들어 비율만 움직인다.
    /// </summary>
    // 뼈의 위치가 모두 정해진 뒤에 움직임을 읽어야 하므로 CharacterWeaponIK보다 늦게 실행한다.
    [DefaultExecutionOrder(100)]
    public class JellyMesh : MonoBehaviour
    {
        private const float MaxStep = 0.01f;
        private const float FullWeight = 100f;
        // 물결이 거리에 따라 차례로 번지도록 몸을 나누는 고리의 수. 고리마다 sin, cos 셰이프를 하나씩 쓴다.
        private const int RingCount = 4;
        // 물결이 닿을 때 갑자기 튀지 않도록 커지는 시간(초)
        private const float RippleAttack = 0.06f;
        private const int MaxRipples = 8;

        [Serializable]
        private struct StiffBone
        {
            public Transform bone;
            [Tooltip("물결을 받는 정도. 0이면 일렁이지 않는다")]
            [Range(0f, 1f)] public float softness;
        }

        /// <summary>한 덩어리로 출렁이는 부위. 뼈에서 멀리 튀어나온 곳일수록 크게 움직인다.</summary>
        [Serializable]
        private class SoftPart
        {
            [Tooltip("이 뼈들에 붙은 살이 함께 출렁인다. 첫 번째 뼈의 움직임을 따라간다")]
            public Transform[] bones;
            [Tooltip("뼈에서 이만큼 떨어진 곳부터 출렁인다. 키에 대한 비율")]
            [Min(0f)] public float startDistance;
            [Tooltip("뼈에서 이만큼 떨어진 곳이 가장 크게 출렁인다. 키에 대한 비율")]
            [Min(0f)] public float fullDistance;
            [Min(0.1f)] public float frequency;
            [Range(0.02f, 1f)] public float damping;
            [Tooltip("최대로 밀려나는 거리(m)")]
            [Min(0f)] public float maxOffset;

            [NonSerialized] public int FirstShape;
            [NonSerialized] public Matrix4x4 BindPose;
            [NonSerialized] public Vector3 Position;
            [NonSerialized] public Vector3 Velocity;
        }

        private struct Ripple
        {
            public float Time;
            public float Power;
        }

        [SerializeField] private WeaponController weaponController;
        [SerializeField] private SkinnedMeshRenderer meshRenderer;

        [Header("물결")]
        [Tooltip("물결이 시작되는 뼈")]
        [SerializeField] private Transform rippleOrigin;
        [Tooltip("물결의 높이. 키에 대한 비율")]
        [SerializeField, Range(0f, 0.05f)] private float rippleHeight = 0.014f;
        [Tooltip("물결 사이의 간격. 키에 대한 비율")]
        [SerializeField, Range(0.05f, 1f)] private float rippleLength = 0.24f;
        [Tooltip("1초에 일렁이는 횟수")]
        [SerializeField, Min(0.1f)] private float rippleFrequency = 4.5f;
        [Tooltip("충격이 가슴에서 몸 끝으로 번지는 속도. 1초에 키의 몇 배를 가는지")]
        [SerializeField, Min(0.1f)] private float rippleSpeed = 2.5f;
        [Tooltip("물결이 잦아드는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float rippleDuration = 0.45f;
        [Tooltip("연사로 물결이 겹칠 때의 최대 세기")]
        [SerializeField, Min(0f)] private float maxRipplePower = 2f;
        [Tooltip("얼굴이나 발처럼 덜 일렁여야 하는 부위")]
        [SerializeField] private StiffBone[] stiffBones;

        [Header("말랑한 부위")]
        [SerializeField] private SoftPart[] softParts;

        private readonly List<Ripple> _ripples = new();
        private Mesh _originalMesh;
        private Mesh _mesh;
        private float _ringSpacing;
        // 말랑한 부위의 셰이프 하나가 움직이는 거리. 모델마다 메시 단위가 달라서 키를 기준으로 정한다.
        private float _unit;

        private void Awake()
        {
            _originalMesh = meshRenderer.sharedMesh;
            if (!_originalMesh.isReadable)
            {
                Debug.LogWarning($"{_originalMesh.name} 메시를 읽을 수 없어 일렁이는 효과를 끕니다. 모델의 Import Settings에서 Read/Write를 켜 주세요.", this);
                enabled = false;
                return;
            }

            _mesh = Instantiate(_originalMesh);
            BuildShapes();
            meshRenderer.sharedMesh = _mesh;
        }

        private void OnEnable()
        {
            weaponController.WeaponFired += OnWeaponFired;

            foreach (SoftPart part in softParts)
            {
                part.Position = part.bones[0].position;
                part.Velocity = Vector3.zero;
            }
        }

        private void OnDisable()
        {
            weaponController.WeaponFired -= OnWeaponFired;
            _ripples.Clear();

            if (_mesh == null) return;
            for (int i = 0; i < _mesh.blendShapeCount; i++)
                meshRenderer.SetBlendShapeWeight(i, 0f);
        }

        private void OnDestroy()
        {
            if (_mesh == null) return;

            if (meshRenderer != null) meshRenderer.sharedMesh = _originalMesh;
            Destroy(_mesh);
        }

        private void OnWeaponFired(Weapon weapon)
        {
            if (_ripples.Count == MaxRipples) _ripples.RemoveAt(0);
            _ripples.Add(new Ripple { Time = Time.time, Power = weapon.Data.Recoil });
        }

        private void LateUpdate()
        {
            UpdateRipples();

            foreach (SoftPart part in softParts)
                UpdateSoftPart(part);
        }

        // sin(거리 - 시간) = sin(거리)cos(시간) - cos(거리)sin(시간)이므로, 두 셰이프의 비율만 바꿔도 물결이 바깥으로 흐른다.
        private void UpdateRipples()
        {
            float phase = 2f * Mathf.PI * rippleFrequency * Time.time;

            for (int ring = 0; ring < RingCount; ring++)
            {
                float arrival = ring * _ringSpacing / rippleSpeed;
                float power = 0f;
                foreach (Ripple ripple in _ripples)
                    power += ripple.Power * GetRippleFade(Time.time - ripple.Time - arrival);

                float weight = Mathf.Min(power, maxRipplePower) * FullWeight;
                meshRenderer.SetBlendShapeWeight(ring * 2, weight * Mathf.Cos(phase));
                meshRenderer.SetBlendShapeWeight(ring * 2 + 1, -weight * Mathf.Sin(phase));
            }
        }

        private float GetRippleFade(float age)
        {
            return age <= 0f ? 0f : Mathf.Clamp01(age / RippleAttack) * Mathf.Exp(-age / rippleDuration);
        }

        // 부위가 스프링으로 뼈에 매달려 있다고 보고, 뼈보다 뒤처진 만큼 메시를 옮긴다.
        private void UpdateSoftPart(SoftPart part)
        {
            Transform bone = part.bones[0];
            Vector3 anchor = bone.position;
            float omega = 2f * Mathf.PI * part.frequency;

            int count = Mathf.CeilToInt(Time.deltaTime / MaxStep);
            for (int i = 0; i < count; i++)
            {
                float step = Time.deltaTime / count;
                part.Velocity += (omega * omega * (anchor - part.Position) - 2f * part.damping * omega * part.Velocity) * step;
                part.Position += part.Velocity * step;
            }

            Vector3 offset = part.Position - anchor;
            // 빠르게 돌아설 때도 늘어나지 않도록, 최대 거리에 가까울수록 덜 움직인다.
            offset *= part.maxOffset / (part.maxOffset + offset.magnitude);

            // 셰이프는 뼈가 움직이기 전의 메시 좌표로 만들었으므로, 월드의 이동량을 그 좌표로 바꾼다.
            Vector3 local = (bone.localToWorldMatrix * part.BindPose).inverse.MultiplyVector(offset);
            for (int axis = 0; axis < 3; axis++)
                meshRenderer.SetBlendShapeWeight(part.FirstShape + axis, local[axis] / _unit * FullWeight);
        }

        private void BuildShapes()
        {
            Vector3[] vertices = _originalMesh.vertices;
            Vector3[] normals = _originalMesh.normals;
            BoneWeight[] weights = _originalMesh.boneWeights;
            Matrix4x4[] bindPoses = _originalMesh.bindposes;
            Transform[] bones = meshRenderer.bones;

            Vector3 size = _originalMesh.bounds.size;
            float height = Mathf.Max(size.x, size.y, size.z);
            _unit = height * 0.1f;

            AddRippleShapes(vertices, normals, weights, bindPoses, bones, height);
            foreach (SoftPart part in softParts)
                AddSoftPartShapes(part, vertices, weights, bindPoses, bones, height);
        }

        private void AddRippleShapes(Vector3[] vertices, Vector3[] normals, BoneWeight[] weights, Matrix4x4[] bindPoses, Transform[] bones, float height)
        {
            Vector3 origin = GetBindPosition(bindPoses[Array.IndexOf(bones, rippleOrigin)]);

            var softness = new float[bones.Length];
            Array.Fill(softness, 1f);
            foreach (StiffBone stiff in stiffBones)
                softness[Array.IndexOf(bones, stiff.bone)] = stiff.softness;

            float maxDistance = 0f;
            foreach (Vector3 vertex in vertices)
                maxDistance = Mathf.Max(maxDistance, Vector3.Distance(vertex, origin));
            float spacing = maxDistance / (RingCount - 1);
            _ringSpacing = spacing / height;

            Vector3[] directions = GetOutwardDirections(vertices, weights, bindPoses, bones, height);
            float waveNumber = 2f * Mathf.PI / (rippleLength * height);
            var deltas = new Vector3[vertices.Length];
            var normalDeltas = new Vector3[vertices.Length];

            for (int shape = 0; shape < RingCount * 2; shape++)
            {
                int ring = shape / 2;
                bool isSin = shape % 2 == 0;

                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 fromOrigin = vertices[i] - origin;
                    float distance = fromOrigin.magnitude;
                    // 이웃한 고리끼리 겹치면서 합이 1이 되므로 경계가 보이지 않는다.
                    float share = Mathf.Max(0f, 1f - Mathf.Abs(distance / spacing - ring));
                    float amplitude = share * rippleHeight * height * GetWeighted(weights[i], softness);

                    float angle = distance * waveNumber;
                    float wave = isSin ? Mathf.Sin(angle) : Mathf.Cos(angle);
                    float slope = (isSin ? Mathf.Cos(angle) : -Mathf.Sin(angle)) * waveNumber;

                    deltas[i] = directions[i] * (amplitude * wave);
                    // 표면이 기운 만큼 노멀도 기울여야 빛을 받아 물결이 보인다.
                    Vector3 along = distance > 0f ? Vector3.ProjectOnPlane(fromOrigin / distance, normals[i]) : Vector3.zero;
                    normalDeltas[i] = along * (-amplitude * slope * Vector3.Dot(directions[i], normals[i]));
                }

                _mesh.AddBlendShapeFrame($"Ripple{ring}{(isSin ? "Sin" : "Cos")}", FullWeight, deltas, normalDeltas, null);
            }
        }

        private void AddSoftPartShapes(SoftPart part, Vector3[] vertices, BoneWeight[] weights, Matrix4x4[] bindPoses, Transform[] bones, float height)
        {
            part.FirstShape = _mesh.blendShapeCount;
            part.BindPose = bindPoses[Array.IndexOf(bones, part.bones[0])];

            var belongs = new float[bones.Length];
            var positions = new Vector3[part.bones.Length];
            for (int i = 0; i < part.bones.Length; i++)
            {
                int index = Array.IndexOf(bones, part.bones[i]);
                belongs[index] = 1f;
                positions[i] = GetBindPosition(bindPoses[index]);
            }

            var amounts = new float[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                float distance = GetDistanceToBones(vertices[i], positions) / height;
                float reach = Mathf.InverseLerp(part.startDistance, part.fullDistance, distance);
                amounts[i] = GetWeighted(weights[i], belongs) * reach * reach;
            }

            var deltas = new Vector3[vertices.Length];
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 direction = Vector3.zero;
                direction[axis] = _unit;
                for (int i = 0; i < vertices.Length; i++)
                    deltas[i] = direction * amounts[i];

                _mesh.AddBlendShapeFrame($"{part.bones[0].name}Soft{axis}", FullWeight, deltas, null, null);
            }
        }

        // 뼈를 차례로 이은 선까지의 거리
        private static float GetDistanceToBones(Vector3 point, Vector3[] positions)
        {
            float distance = Vector3.Distance(point, positions[0]);
            for (int i = 1; i < positions.Length; i++)
                distance = Mathf.Min(distance, Vector3.Distance(point, GetClosestPoint(point, positions[i - 1], positions[i])));

            return distance;
        }

        private static float GetWeighted(BoneWeight weight, float[] values)
        {
            return weight.weight0 * values[weight.boneIndex0]
                + weight.weight1 * values[weight.boneIndex1]
                + weight.weight2 * values[weight.boneIndex2]
                + weight.weight3 * values[weight.boneIndex3];
        }

        private static Vector3 GetBindPosition(Matrix4x4 bindPose) => bindPose.inverse.GetColumn(3);

        // 노멀 방향으로 밀면 옷의 안쪽 면과 바깥쪽 면이 서로 반대로 움직여 뚫고 나온다.
        // 뼈에서 바깥으로 향하는 방향을 쓰면 겹쳐진 옷과 피부가 함께 움직인다.
        private static Vector3[] GetOutwardDirections(Vector3[] vertices, BoneWeight[] weights, Matrix4x4[] bindPoses, Transform[] bones, float height)
        {
            var starts = new Vector3[bones.Length];
            var ends = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                starts[i] = GetBindPosition(bindPoses[i]);
                // 팔다리처럼 하나로 이어진 뼈는 다음 관절까지의 선을, 여러 갈래로 나뉘는 뼈는 관절의 위치를 중심으로 삼는다.
                int child = bones[i].childCount == 1 ? Array.IndexOf(bones, bones[i].GetChild(0)) : -1;
                ends[i] = child >= 0 ? GetBindPosition(bindPoses[child]) : starts[i];
            }

            // 뼈와 아주 가까운 곳은 방향이 갑자기 뒤집히므로 덜 움직인다.
            float fullDistance = height * 0.02f;
            var directions = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                BoneWeight weight = weights[i];
                Vector3 outward = GetOutward(vertices[i], starts[weight.boneIndex0], ends[weight.boneIndex0]) * weight.weight0
                    + GetOutward(vertices[i], starts[weight.boneIndex1], ends[weight.boneIndex1]) * weight.weight1
                    + GetOutward(vertices[i], starts[weight.boneIndex2], ends[weight.boneIndex2]) * weight.weight2
                    + GetOutward(vertices[i], starts[weight.boneIndex3], ends[weight.boneIndex3]) * weight.weight3;
                directions[i] = outward / Mathf.Max(outward.magnitude, fullDistance);
            }

            return directions;
        }

        private static Vector3 GetOutward(Vector3 point, Vector3 start, Vector3 end) => point - GetClosestPoint(point, start, end);

        private static Vector3 GetClosestPoint(Vector3 point, Vector3 start, Vector3 end)
        {
            Vector3 line = end - start;
            float lengthSquared = line.sqrMagnitude;
            return lengthSquared > 0f ? start + line * Mathf.Clamp01(Vector3.Dot(point - start, line) / lengthSquared) : start;
        }
    }
}
