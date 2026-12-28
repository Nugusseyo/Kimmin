using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 적이 들거나 쓴 소품. 죽으면 손에서 떨어져 가장 얇은 면으로 바닥에 눕는다.
    /// 본의 자식인 채로 월드 자세만 덮어쓰므로, 풀에 반납될 때 부모를 바꿀 필요가 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyProp : MonoBehaviour
    {
        private const float Gravity = 9.8f;
        private const float HopSpeed = 1.2f;
        private const float PushSpeed = 0.7f;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Bounds bounds;
        private Vector3 startCenter;
        private Vector3 push;
        private Quaternion startRotation;
        private Quaternion landRotation;
        private float landHeight;
        private float gravity;
        private float landTime;
        private float time;
        private bool cached;
        private bool dropped;

        /// <param name="body">소품이 밀려날 방향의 기준이 되는 적</param>
        /// <param name="maxTime">이 시간 안에는 반드시 바닥에 닿는다</param>
        public void Drop(Transform body, float groundY, float maxTime)
        {
            Cache();
            dropped = true;
            time = 0f;
            startRotation = transform.rotation;
            startCenter = transform.TransformPoint(bounds.center);

            var size = transform.lossyScale.x;
            var axis = ThinAxis(bounds.size);
            var worldAxis = startRotation * axis;
            landRotation = Quaternion.FromToRotation(worldAxis, worldAxis.y >= 0f ? Vector3.up : Vector3.down)
                           * startRotation;
            landHeight = groundY + Vector3.Dot(bounds.extents, axis) * size;

            var fall = Mathf.Max(0f, startCenter.y - landHeight);
            var natural = (HopSpeed + Mathf.Sqrt(HopSpeed * HopSpeed + 2f * Gravity * fall)) / Gravity;
            landTime = Mathf.Max(0.05f, Mathf.Min(natural, maxTime));
            gravity = 2f * (fall + HopSpeed * landTime) / (landTime * landTime);

            // 시체는 뒤로 쓰러지므로 앞의 소품은 바깥으로, 등에 멘 소품은 옆으로 보낸다.
            var offset = body.InverseTransformPoint(startCenter);
            offset.y = 0f;
            if (offset.z < 0f) offset = offset.x < 0f ? Vector3.left : Vector3.right;
            push = body.TransformDirection(offset.normalized) * (PushSpeed * Mathf.Max(1f, size));
        }

        public void Restore()
        {
            if (!dropped) return;
            dropped = false;
            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
        }

        private void LateUpdate()
        {
            if (dropped) Advance(Time.deltaTime);
        }

        // Animator가 본을 움직인 뒤에 덮어쓴다.
        internal void Advance(float deltaTime)
        {
            time = Mathf.Min(time + deltaTime, landTime);
            var center = startCenter + push * time;
            center.y = time >= landTime
                ? landHeight
                : Mathf.Max(landHeight, startCenter.y + HopSpeed * time - 0.5f * gravity * time * time);

            var rotation = Quaternion.Slerp(startRotation, landRotation, time / landTime);
            // 사망 연출로 줄어드는 크기까지 반영해 중심을 맞춘다.
            var pivotOffset = rotation * Vector3.Scale(bounds.center, transform.lossyScale);
            transform.SetPositionAndRotation(center - pivotOffset, rotation);
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;

            var first = true;
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh.bounds;
                var matrix = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (var i = 0; i < 8; i++)
                {
                    var corner = mesh.center + Vector3.Scale(mesh.extents,
                        new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var point = matrix.MultiplyPoint3x4(corner);
                    if (first) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    first = false;
                }
            }
        }

        private static Vector3 ThinAxis(Vector3 size)
        {
            if (size.x <= size.y && size.x <= size.z) return Vector3.right;
            return size.y <= size.z ? Vector3.up : Vector3.forward;
        }
    }
}
