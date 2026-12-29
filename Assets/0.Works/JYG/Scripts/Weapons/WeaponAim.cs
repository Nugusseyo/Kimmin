using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>무기를 화면의 정해진 위치에 두고, 화면 좌표가 가리키는 지점을 바라보게 한다. 근처에 적이 있으면 그 적을 조준한다.</summary>
    public class WeaponAim : MonoBehaviour
    {
        // 표면에 딱 붙은 점은 움직이는 대상을 스칠 수 있어, 조금 안쪽을 노린다.
        private const float HitPointDepth = 0.1f;
        // 스스로 조준하는 무기가 대상을 바꿀 때 홱 돌지 않게 한다. 클수록 빨리 돈다.
        private const float LookSpeed = 14f;
        // 조준점 쪽으로 이만큼(도) 돌아왔으면 다시 조준점을 바로 따른다.
        private const float LookReturnAngle = 1f;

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

        [Header("오토에임")]
        [SerializeField] private bool autoAim = true;
        [Tooltip("조준점으로 쏘는 구체 레이의 반지름. 클수록 조준점에서 먼 적도 잡는다. 무기 데이터의 AutoAimScale을 곱해서 쓴다")]
        [SerializeField, Min(0f)] private float autoAimRadius = 2.5f;

        private readonly RaycastHit[] _hits = new RaycastHit[64];
        private Camera _camera;
        private WeaponController _controller;
        private AimTarget _lookTarget;
        private bool _isLookingAway;
        private Vector3 _shiftPosition;
        private float _shiftRatio;

        public Vector2 ScreenPosition { get; private set; }
        /// <summary>오토에임이 잡은 대상. 없으면 IsValid가 false다.</summary>
        public AimTarget Target { get; private set; }
        /// <summary>무기가 바라보는 지점.</summary>
        public Vector3 AimPoint { get; private set; }
        /// <summary>오토에임을 거치지 않고 조준점이 그대로 가리키는 지점.</summary>
        public Vector3 PointedPosition { get; private set; }

        private void Awake()
        {
            _camera = Camera.main;
            _controller = GetComponent<WeaponController>();
        }

        public void Aim(Vector2 screenPosition)
        {
            ScreenPosition = screenPosition;

            Vector3 weaponPosition = _camera.ViewportToWorldPoint(
                new Vector3(viewportPosition.x, viewportPosition.y, weaponDistance));
            weaponPosition = Vector3.Lerp(weaponPosition, _shiftPosition, _shiftRatio);
            AimPoint = GetAimPoint(screenPosition);
            weaponHolder.SetPositionAndRotation(weaponPosition, GetHolderRotation(weaponPosition));
        }

        /// <summary>무기를 화면의 정해진 위치에서 position 쪽으로 ratio(0~1)만큼 옮긴다. 0이면 제자리다.</summary>
        public void Shift(Vector3 position, float ratio)
        {
            _shiftPosition = position;
            _shiftRatio = ratio;
        }

        /// <summary>잡은 대상이 화면에서 다른 적이나 벽에 가려지지 않고 보이면, 보이는 그 지점을 구한다.</summary>
        public bool TryGetSight(out RaycastHit sight)
        {
            sight = default;
            if (!Target.IsValid) return false;

            Vector3 origin = _camera.ScreenPointToRay(ScreenPosition).GetPoint(weaponDistance);
            return Physics.Linecast(origin, Target.Position, out sight, aimLayers, QueryTriggerInteraction.Ignore)
                && Target.Owns(sight.collider);
        }

        /// <summary>조준점과 상관없이 무기가 대상을 바라보게 한다. 대상이 사라지거나 빈 대상(default)을 넘기면 다시 조준점을 따른다.</summary>
        public void LookAt(AimTarget target) => _lookTarget = target;

        private Quaternion GetHolderRotation(Vector3 position)
        {
            Vector3 up = _camera.transform.up;
            Quaternion toAim = Quaternion.LookRotation(AimPoint - position, up);
            if (_lookTarget.IsValid) _isLookingAway = true;
            if (!_isLookingAway) return toAim;

            Quaternion goal = _lookTarget.IsValid ? Quaternion.LookRotation(_lookTarget.Position - position, up) : toAim;
            Quaternion rotation = Quaternion.Slerp(weaponHolder.rotation, goal, 1f - Mathf.Exp(-LookSpeed * Time.deltaTime));
            if (!_lookTarget.IsValid && Quaternion.Angle(rotation, toAim) < LookReturnAngle) _isLookingAway = false;

            return rotation;
        }

        // 총과 카메라의 위치가 다르므로, 마우스가 가리키는 실제 지점을 찾아야 투사체가 커서로 날아간다.
        private Vector3 GetAimPoint(Vector2 screenPosition)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            Vector3 origin = ray.GetPoint(weaponDistance);

            bool isHit = Physics.Raycast(origin, ray.direction, out RaycastHit hit, aimDistance, aimLayers, QueryTriggerInteraction.Ignore);
            PointedPosition = isHit ? hit.point : origin + ray.direction * aimDistance;
            Target = autoAim ? FindTarget(origin, ray.direction, isHit, hit) : default;

            return Target.IsValid ? Target.Position : PointedPosition;
        }

        // 조준점이 대상을 직접 가리키면 그 부위를, 아니면 구체 레이에 닿은 적의 몸통을 잡는다.
        private AimTarget FindTarget(Vector3 origin, Vector3 direction, bool isHit, RaycastHit hit)
        {
            if (isHit)
            {
                var damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null && damageable.IsAlive)
                    return new AimTarget(damageable, hit.collider.transform, hit.point + direction * HitPointDepth);
            }

            Enemy enemy = FindEnemyNearAim(origin, direction);
            return enemy != null ? new AimTarget(enemy.Health, enemy.AttachPoint, enemy.AttachPoint.position) : default;
        }

        /// <summary>구체 레이에 닿은 적 중 조준점에 가장 가까운 적을 찾는다.</summary>
        private Enemy FindEnemyNearAim(Vector3 origin, Vector3 direction)
        {
            // 바닥이 먼저 닿아도 그 뒤의 적을 찾아야 하므로 닿은 것을 모두 확인한다.
            float radius = autoAimRadius * (_controller.CurrentWeapon != null ? _controller.CurrentWeapon.Data.AutoAimScale : 1f);
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, _hits, aimDistance, aimLayers, QueryTriggerInteraction.Ignore);
            Vector3 cameraPosition = _camera.transform.position;
            Enemy nearest = null;
            float nearestAngle = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var enemy = _hits[i].collider.GetComponentInParent<Enemy>();
                if (enemy == null || !enemy.IsAlive) continue;

                float angle = Vector3.Angle(direction, enemy.AttachPoint.position - cameraPosition);
                if (angle >= nearestAngle || IsBlocked(origin, enemy.AttachPoint.position)) continue;

                nearest = enemy;
                nearestAngle = angle;
            }

            return nearest;
        }

        // 다른 적이나 투사체는 가려도 되지만, 벽이나 바닥 뒤의 적은 잡지 않는다.
        private bool IsBlocked(Vector3 origin, Vector3 point)
        {
            return Physics.Linecast(origin, point, out RaycastHit hit, aimLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<IDamageable>() == null;
        }
    }
}
