using UnityEngine;
using UnityEngine.InputSystem;

namespace JCJ.Testing
{
    /// <summary>
    /// 마우스로 쏘는 임시 총. 무기 담당이 참고할 수 있는 최소 피격 예시이기도 하다.
    /// 기본값은 상점의 강화 전 '고양이 연발'과 같다.
    /// </summary>
    public sealed class TestGun : MonoBehaviour
    {
        [SerializeField] internal Camera aimCamera;
        [SerializeField] internal EnemySpawner spawner;
        [Tooltip("자동 사격 때 조준점이 총구를 따라가게 한다. 비워도 된다")]
        [SerializeField] internal WeakPointHud hud;
        [SerializeField, Min(0)] internal float damage = 10f;
        [SerializeField, Min(0.01f)] internal float interval = 0.143f;
        [SerializeField, Min(1)] internal int magazine = 18;
        [SerializeField, Min(0)] internal float reloadTime = 1.4f;
        [SerializeField, Min(0)] private float knockback = 1f;

        private readonly Collider[] nearby = new Collider[64];
        private float timer;

        public bool AutoFire { get; set; }
        public int Ammo { get; private set; }

        private void Awake() => Ammo = magazine;

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            if (Ammo <= 0) Ammo = magazine;

            if (AutoFire)
            {
                if (!TryAimAtNearest(out var autoRay)) return;
                if (hud) hud.AimScreenPoint = aimCamera.WorldToScreenPoint(autoRay.GetPoint(10f));
                Fire(autoRay);
                return;
            }
            if (hud) hud.AimScreenPoint = null;

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
                Fire(aimCamera.ScreenPointToRay(mouse.position.ReadValue()));
        }

        private void Fire(Ray ray)
        {
            Ammo--;
            timer = Ammo > 0 ? interval : reloadTime;
            if (!Physics.Raycast(ray, out var hit, 200f)) return;
            var target = hit.collider.GetComponentInParent<IDamageable>();
            target?.TakeDamage(new DamageInfo(damage, hit.point, ray.direction, knockback));
        }

        private bool TryAimAtNearest(out Ray ray)
        {
            var origin = aimCamera.transform.position;
            if (TryFindThreat(out var threat))
            {
                ray = new Ray(origin, threat - origin);
                return true;
            }
            var best = float.MaxValue;
            var direction = Vector3.zero;
            foreach (var enemy in spawner.ActiveEnemies)
            {
                if (!enemy.IsAlive || enemy.State == EnemyState.Spawning) continue;
                var offset = enemy.AttachPoint.position - origin;
                if (offset.sqrMagnitude >= best) continue;
                best = offset.sqrMagnitude;
                direction = offset;
            }
            ray = new Ray(origin, direction);
            return best < float.MaxValue;
        }

        // 사람처럼 가까운 투사체를 먼저 떨어뜨리고, 열린 약점(보스부터)을 노린다.
        private bool TryFindThreat(out Vector3 point)
        {
            var count = Physics.OverlapSphereNonAlloc(spawner.targetPoint.position, 8f, nearby);
            for (var i = 0; i < count; i++)
            {
                if (!nearby[i].TryGetComponent<EnemyProjectile>(out var projectile) || !projectile.IsAlive) continue;
                point = projectile.transform.position;
                return true;
            }
            point = default;
            var found = false;
            foreach (var enemy in spawner.ActiveEnemies)
                foreach (var weakPoint in enemy.WeakPoints)
                {
                    if (!weakPoint.IsAlive || found && !enemy.Data.IsBoss) continue;
                    point = weakPoint.transform.position;
                    found = true;
                }
            return found;
        }
    }
}
