using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>무기를 화면의 정해진 위치에 두고, 화면 좌표가 가리키는 지점을 바라보게 한다.</summary>
    public class WeaponAim : MonoBehaviour
    {
        [SerializeField] private Transform weaponHolder;

        [Header("화면 배치")]
        [Tooltip("(0, 0)은 화면 좌측 하단, (1, 1)은 우측 상단")]
        [SerializeField] private Vector2 viewportPosition = new(0.15f, 0.15f);
        [Tooltip("카메라에서 무기까지의 거리")]
        [SerializeField, Min(0.1f)] private float weaponDistance = 3f;

        [Header("조준")]
        [Tooltip("마우스 아래에 맞을 대상이 없을 때 조준할 거리")]
        [SerializeField, Min(1f)] private float aimDistance = 50f;
        [SerializeField] private LayerMask aimLayers = Physics.DefaultRaycastLayers;

        private Camera _camera;

        public Vector2 ScreenPosition { get; private set; }

        private void Awake()
        {
            _camera = Camera.main;
        }

        public void Aim(Vector2 screenPosition)
        {
            ScreenPosition = screenPosition;

            Vector3 weaponPosition = _camera.ViewportToWorldPoint(
                new Vector3(viewportPosition.x, viewportPosition.y, weaponDistance));
            Vector3 direction = GetAimPoint(screenPosition) - weaponPosition;

            weaponHolder.SetPositionAndRotation(
                weaponPosition, Quaternion.LookRotation(direction, _camera.transform.up));
        }

        // 총과 카메라의 위치가 다르므로, 마우스가 가리키는 실제 지점을 찾아야 투사체가 커서로 날아간다.
        private Vector3 GetAimPoint(Vector2 screenPosition)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            Vector3 origin = ray.GetPoint(weaponDistance);

            return Physics.Raycast(origin, ray.direction, out RaycastHit hit, aimDistance, aimLayers, QueryTriggerInteraction.Ignore)
                ? hit.point
                : origin + ray.direction * aimDistance;
        }
    }
}
