using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>JYG의 탄환 프리팹에 함께 붙어, 어느 무기의 탄환이 어디에 맞았는지 WeaponHits에 알린다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Projectile))]
    public sealed class WeaponBullet : MonoBehaviour
    {
        [Tooltip("무기 번호. 상점, HUD와 같다(0 강아지 대포, 1 고양이 연발, 2 딱따구리, 3 고슴도치, 4 벌)")]
        [SerializeField, Range(0, 4)] private int weaponNumber;

        internal int WeaponNumber => weaponNumber;

        private void OnTriggerEnter(Collider other)
        {
            if (other.isTrigger) return;
            var receiver = other.GetComponentInParent<WeaponHitReceiver>();
            if (receiver) receiver.Touch(this, other.ClosestPoint(transform.position));
        }
    }
}
