using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>부메랑. 던져서 적을 맞히면 가장 가까운 다른 적에게 튕겨 간다.</summary>
    [CreateAssetMenu(fileName = "Boomerang", menuName = "JYG/Item/Boomerang")]
    public class BoomerangDataSO : ThrownItemDataSO
    {
        [Header("부메랑")]
        [SerializeField] private Boomerang boomerangPrefab;
        [field: Tooltip("맞을 때마다 주는 피해")]
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 35f;
        [field: Tooltip("처음 맞힌 뒤 다른 적에게 튕기는 최대 횟수")]
        [field: SerializeField, Min(0)] public int MaxBounces { get; private set; } = 4;
        [field: Tooltip("이 거리(m) 안에 다른 적이 있어야 튕긴다")]
        [field: SerializeField, Min(0f)] public float BounceRange { get; private set; } = 12f;

        public override void Throw(Vector3 origin, WeaponAim aim)
        {
            Vector3 offset = aim.AimPoint - origin;
            Instantiate(boomerangPrefab, origin, Quaternion.LookRotation(offset)).Init(this, aim.Target, offset.magnitude);
        }
    }
}
