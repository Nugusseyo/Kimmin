using System;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>팔이나 다리의 세 뼈를 움직여 끝(손, 발)을 목표 지점에 놓는다.</summary>
    [Serializable]
    public class LimbIK
    {
        [Tooltip("위팔 또는 허벅지")]
        [SerializeField] private Transform upper;
        [Tooltip("아래팔 또는 종아리")]
        [SerializeField] private Transform lower;
        [Tooltip("손 또는 발")]
        [SerializeField] private Transform end;
        [Tooltip("손목에서 실제로 무기를 쥐는 곳까지의 거리. 아래팔 길이에 대한 비율")]
        [SerializeField, Min(0f)] private float gripRatio;
        [Tooltip("팔꿈치나 무릎이 향할 방향. 캐릭터 기준")]
        [SerializeField] private Vector3 bendDirection = Vector3.down;

        // 몸이 눌리고 늘어나는 동안에는 뼈를 돌리면 길이도 조금 달라져서, 몇 번 되풀이해 맞춘다.
        private const int Iterations = 3;

        public Transform End => end;

        /// <summary>target이 닿지 않을 만큼 멀면, 닿기 위해 몸이 움직여야 하는 만큼을 구한다.</summary>
        public Vector3 GetShortfall(Vector3 target)
        {
            float length = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, end.position) * (1f + gripRatio);
            Vector3 toTarget = target - upper.position;
            return toTarget - Vector3.ClampMagnitude(toTarget, length * 0.99f);
        }

        public void Solve(Vector3 target, Quaternion bodyRotation)
        {
            for (int i = 0; i < Iterations; i++)
                SolveOnce(target, bodyRotation);
        }

        private void SolveOnce(Vector3 target, Quaternion bodyRotation)
        {
            Vector3 root = upper.position;
            float upperLength = Vector3.Distance(root, lower.position);
            float lowerLength = Vector3.Distance(lower.position, end.position) * (1f + gripRatio);

            Vector3 toTarget = target - root;
            Vector3 direction = toTarget.normalized;
            // 닿지 않는 거리면 쭉 뻗는 데서 멈춘다.
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);

            // 세 변의 길이를 알고 있으므로 코사인 법칙으로 팔꿈치(무릎) 위치를 구한다.
            float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
            float outward = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 bendOut = Vector3.ProjectOnPlane(bodyRotation * bendDirection, direction).normalized;
            Vector3 middle = root + direction * along + bendOut * outward;

            Point(upper, lower, middle);
            Point(lower, end, root + direction * distance);
        }

        /// <summary>bone에서 child로 향하는 방향이 target을 가리키도록 bone을 돌린다.</summary>
        private static void Point(Transform bone, Transform child, Vector3 target)
        {
            Vector3 origin = bone.position;
            bone.rotation = Quaternion.FromToRotation(child.position - origin, target - origin) * bone.rotation;
        }
    }
}
