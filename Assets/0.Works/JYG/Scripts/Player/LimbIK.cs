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
        [Tooltip("손목이 꺾일 수 있는 최대 각도")]
        [SerializeField, Range(0f, 90f)] private float maxWristBend = 60f;
        [Tooltip("팔꿈치나 무릎이 향할 방향. 캐릭터 기준")]
        [SerializeField] private Vector3 bendDirection = Vector3.down;

        // 몸이 눌리고 늘어나는 동안에는 뼈를 돌리면 길이도 조금 달라져서, 몇 번 되풀이해 맞춘다.
        private const int Iterations = 3;
        // 손의 방향이 손목 위치를, 손목 위치가 다시 꺾이는 각도를 바꾸므로 되풀이해 맞춘다.
        private const int GripIterations = 12;
        // 관절이 완전히 펴지면 조금만 움직여도 팔꿈치가 튀므로 살짝 굽혀 둔다.
        private const float MaxStretch = 0.99f;
        // 손 뼈에서 손끝(소매 끝)을 향하는 축
        private static readonly Vector3 HandAxis = Vector3.up;

        public Transform End => end;

        private float HandLength => Vector3.Distance(lower.position, end.position) * gripRatio;

        /// <summary>손끝이나 발이 target에 닿지 않을 만큼 멀면, 닿기 위해 몸이 움직여야 하는 만큼을 구한다.</summary>
        public Vector3 GetShortfall(Vector3 target)
        {
            float length = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, end.position) + HandLength;
            Vector3 toTarget = target - upper.position;
            return toTarget - Vector3.ClampMagnitude(toTarget, length * MaxStretch);
        }

        /// <summary>손끝을 grip에 대고, 손이 grip의 앞(파란 축)을 향하게 한다. 팔이 닿지 않거나 손목이 너무 꺾이면 방향보다 위치를 우선한다.</summary>
        public void Grip(Transform grip, Quaternion bodyRotation)
        {
            Vector3 point = grip.position;
            Vector3 direction = LimitToReach(grip.forward, point);

            for (int i = 0; i < GripIterations; i++)
            {
                SolveOnce(point - direction * HandLength, bodyRotation);

                Vector3 forearm = (end.position - lower.position).normalized;
                Vector3 bent = Vector3.RotateTowards(forearm, grip.forward, maxWristBend * Mathf.Deg2Rad, 0f);
                // 한 번에 다 옮기면 두 자세 사이를 오가며 맞춰지지 않으므로 반씩 다가간다.
                direction = Vector3.Slerp(direction, LimitToReach(bent, point), 0.5f);
            }

            Solve(point - direction * HandLength, bodyRotation);
            end.rotation = Quaternion.FromToRotation(end.rotation * HandAxis, point - end.position) * end.rotation;
        }

        /// <summary>손끝을 point에 댄 채로 팔이 닿을 수 있는 방향 가운데 direction에 가장 가까운 것을 구한다.</summary>
        private Vector3 LimitToReach(Vector3 direction, Vector3 point)
        {
            Vector3 toPoint = point - upper.position;
            float distance = toPoint.magnitude;
            float hand = HandLength;
            float arm = (Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, end.position)) * MaxStretch;

            // 어깨, 손목, 손끝이 이루는 삼각형에서 손이 벌어질 수 있는 각도를 코사인 법칙으로 구한다.
            float cos = (distance * distance + hand * hand - arm * arm) / (2f * distance * hand);
            return Vector3.RotateTowards(toPoint / distance, direction, Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)), 0f);
        }

        /// <summary>손목이나 발목을 target에 놓는다.</summary>
        public void Solve(Vector3 target, Quaternion bodyRotation)
        {
            for (int i = 0; i < Iterations; i++)
                SolveOnce(target, bodyRotation);
        }

        private void SolveOnce(Vector3 target, Quaternion bodyRotation)
        {
            Vector3 root = upper.position;
            float upperLength = Vector3.Distance(root, lower.position);
            float lowerLength = Vector3.Distance(lower.position, end.position);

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
