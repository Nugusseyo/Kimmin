using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>황금 폭탄. 적에게 맞으면 바로 터져 둘레의 적까지 피해를 주고, 이것으로 쓰러진 적은 골드를 더 준다.</summary>
    [CreateAssetMenu(fileName = "GoldenBomb", menuName = "JYG/Item/Golden Bomb")]
    public class GoldenBombDataSO : ThrownItemDataSO
    {
        [Header("황금 폭탄")]
        [SerializeField] private GoldenBomb bombPrefab;
        [Tooltip("던질 수 있는 거리(m)")]
        [SerializeField, Min(1f)] private float maxDistance = 30f;
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 90f;
        [field: Tooltip("폭발이 닿는 반지름(m)")]
        [field: SerializeField, Min(0f)] public float Radius { get; private set; } = 4f;
        [field: Tooltip("이 폭탄으로 쓰러진 적이 주는 골드의 배수")]
        [field: SerializeField, Min(1f)] public float GoldMultiplier { get; private set; } = 2f;
        [field: Tooltip("바닥에 떨어졌을 때 터지기까지의 시간(초). 그 전에 적이 닿으면 바로 터진다")]
        [field: SerializeField, Min(0f)] public float FuseTime { get; private set; } = 1f;
        [field: Tooltip("맞은 적이 밀려나는 속도(m/s)")]
        [field: SerializeField, Min(0f)] public float Knockback { get; private set; } = 6f;
        [field: Tooltip("터질 때 화면이 흔들리는 세기. 0이면 흔들리지 않고, 1이면 보스가 착지할 때만큼 흔들린다")]
        [field: SerializeField, Range(0f, 1f)] public float Shake { get; private set; }

        public override void Throw(Vector3 origin, WeaponAim aim)
        {
            Vector3 offset = Vector3.ClampMagnitude(aim.AimPoint - origin, maxDistance);
            Instantiate(bombPrefab, origin, Quaternion.LookRotation(offset)).Init(this, aim.Target, offset.magnitude);
        }
    }
}
