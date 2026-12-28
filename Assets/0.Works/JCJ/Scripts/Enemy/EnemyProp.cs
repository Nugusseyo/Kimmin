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
        private const float BackPushSpeed = 1.9f;
        private const float LaunchShare = 0.6f;

        [Tooltip("들고 있는 동안만 켜지는 것(제트팩 불꽃 등). 비워도 된다")]
        [SerializeField] internal GameObject liveEffect;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Bounds bounds;
        private Vector3 startCenter;
        private Vector3 push;
        private Quaternion startRotation;
        private Quaternion landRotation;
        private float landHeight;
        private float hop;
        private float gravity;
        private float landTime;
        private float time;
        private bool cached;
        private bool dropped;

        /// <param name="body">소품이 밀려날 방향의 기준이 되는 적</param>
        /// <param name="maxTime">이 시간 안에는 반드시 바닥에 닿는다</param>
        /// <param name="launch">몸이 날아가는 속도(m/s). 소품도 뒤처지며 함께 날아간다</param>
        public void Drop(Transform body, float groundY, float maxTime, Vector3 launch = default)
        {
            Cache();
            dropped = true;
            time = 0f;
            if (liveEffect) liveEffect.SetActive(false);
            startRotation = transform.rotation;
            startCenter = transform.TransformPoint(bounds.center);

            var size = transform.lossyScale.x;
            var axis = ThinAxis(bounds.size);
            var worldAxis = startRotation * axis;
            landRotation = Quaternion.FromToRotation(worldAxis, worldAxis.y >= 0f ? Vector3.up : Vector3.down)
                           * startRotation;
            landHeight = groundY + Vector3.Dot(bounds.extents, axis) * size;

            // 시체는 뒤로 쓰러진다. 앞의 소품은 손에서 튕겨 바깥으로, 등에 멘 소품은 깔리지 않게 옆으로 빠진다.
            var offset = body.InverseTransformPoint(startCenter);
            offset.y = 0f;
            var onBack = offset.z < 0f;
            if (onBack) offset = offset.x < 0f ? Vector3.left : Vector3.right;

            // 거인의 소품이 몸보다 느리게 떨어지지 않도록 크기에 맞춰 빨라진다.
            var giant = Mathf.Max(1f, size);
            push = body.TransformDirection(offset.normalized) * ((onBack ? BackPushSpeed : PushSpeed) * giant)
                   + launch * LaunchShare;
            hop = onBack ? 0f : HopSpeed * giant;
            var fall = Mathf.Max(0f, startCenter.y - landHeight);
            var pull = Gravity * giant;
            var natural = (hop + Mathf.Sqrt(hop * hop + 2f * pull * fall)) / pull;
            landTime = Mathf.Max(0.05f, Mathf.Min(natural, maxTime));
            gravity = 2f * (fall + hop * landTime) / (landTime * landTime);
        }

        public void Restore()
        {
            if (!dropped) return;
            dropped = false;
            if (liveEffect) liveEffect.SetActive(true);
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
                : Mathf.Max(landHeight, startCenter.y + hop * time - 0.5f * gravity * time * time);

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
                if (liveEffect && filter.transform.IsChildOf(liveEffect.transform)) continue;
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
