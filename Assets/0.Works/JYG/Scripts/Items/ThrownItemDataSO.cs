using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>손에 들었다가 던지는 아이템. 던진 뒤의 움직임과 효과는 자식이 Throw에서 만드는 프리팹이 맡는다.</summary>
    public abstract class ThrownItemDataSO : ItemDataSO
    {
        [field: Header("던지기")]
        [field: Tooltip("손에 들고 있는 모습. 던져진 프리팹도 같은 모습을 안에 넣어 쓰므로, 이것만 바꾸면 양쪽이 함께 바뀐다")]
        [field: SerializeField] public GameObject ModelPrefab { get; private set; }
        [field: Tooltip("날아가는 속도(m/s)")]
        [field: SerializeField, Min(0.1f)] public float Speed { get; private set; } = 16f;

        /// <param name="origin">손에서 떠나는 위치</param>
        /// <param name="aim">던지는 순간의 조준</param>
        public abstract void Throw(Vector3 origin, WeaponAim aim);
    }
}
