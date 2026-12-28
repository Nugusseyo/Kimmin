using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 애니메이션이 덮어쓴 뼈 크기를 다시 적용해 체형을 바꾼다.
    /// 약점과 소품이 뼈 위치를 읽기 전에 실행한다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class BodyProportions : MonoBehaviour
    {
        [Serializable]
        public struct Part
        {
            public Transform bone;
            [Min(0.1f)] public float scale;
        }

        [SerializeField] internal Part[] parts = Array.Empty<Part>();

        private void LateUpdate()
        {
            foreach (var part in parts)
                if (part.bone) part.bone.localScale = Vector3.one * part.scale;
        }
    }
}
