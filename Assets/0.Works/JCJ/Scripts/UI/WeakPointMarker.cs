using UnityEngine;

namespace JCJ
{
    /// <summary>약점 하나를 따라다니는 조준 마커. 등장, 조준, 피격, 파괴 연출을 맡는다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ReticleGraphic))]
    public sealed class WeakPointMarker : MonoBehaviour
    {
        private const float OcclusionInterval = 0.1f;
        private const float HitDuration = 0.14f;
        // 연사 중에도 조준 색이 보이도록 절반만 덮는다.
        private const float HitTint = 0.5f;

        [Tooltip("보스 약점에서 기본 마커 대신 나오는 빛과 과녁. 비우면 보스도 기본 마커를 쓴다")]
        [SerializeField] private WeakPointFlare flare;
        [Header("색")]
        [SerializeField] private Color normalColor = new Color(1f, 0.36f, 0.26f);
        [SerializeField] private Color aimedColor = new Color(1f, 0.82f, 0.15f);
        [SerializeField] private Color hitColor = Color.white;
        [Header("크기 (1080p 기준 픽셀)")]
        [SerializeField, Min(8)] private float minRadius = 32f;
        [SerializeField, Min(8)] private float maxRadius = 110f;
        [Header("움직임")]
        [SerializeField] private float spinSpeed = 40f;
        [SerializeField] private float aimedSpinSpeed = 160f;
        [SerializeField, Min(0.01f)] private float appearTime = 0.3f;
        [SerializeField, Min(1)] private float appearScale = 2.4f;
        [SerializeField, Min(0.01f)] private float hideTime = 0.15f;
        [SerializeField, Min(0.01f)] private float breakTime = 0.4f;
        [SerializeField, Min(1)] private float breakScale = 2f;

        private ReticleGraphic graphic;
        private EnemyWeakPoint weakPoint;
        private float appear;
        private float closing;
        private float visibility;
        private float aimed;
        private float hit;
        private float spin;
        private float occlusionTimer;
        private bool occluded;
        private bool blocked;
        private bool broken;
        private bool emphasized;

        internal void Bind(EnemyWeakPoint target)
        {
            if (!graphic) graphic = GetComponent<ReticleGraphic>();
            Unbind();
            weakPoint = target;
            weakPoint.Hit += OnHit;
            weakPoint.Broken += OnBroken;
            appear = closing = visibility = aimed = hit = occlusionTimer = 0f;
            spin = 45f;
            occluded = blocked = broken = false;
            graphic.enabled = false;
            emphasized = flare && target.IsOnBoss;
            if (flare) flare.Begin();
        }

        /// <returns>연출까지 끝나 반납해도 되면 false</returns>
        internal bool Tick(Camera view, Vector2 aimPoint, float deltaTime)
        {
            if (!weakPoint) return false;

            if (weakPoint.IsAlive && !broken) appear = Mathf.Min(1f, appear + deltaTime / appearTime);
            else closing += deltaTime / (broken ? breakTime : hideTime);
            if (closing >= 1f) return false;

            var center = weakPoint.transform.position;
            var screen = view.WorldToScreenPoint(center);
            if (screen.z <= view.nearClipPlane)
            {
                graphic.enabled = false;
                if (flare) flare.enabled = false;
                return true;
            }

            UpdateOcclusion(view, center, deltaTime);
            visibility = Mathf.MoveTowards(visibility, occluded ? 0f : 1f, deltaTime * 8f);

            var resolution = HudScale.Follow(view);
            var edge = view.WorldToScreenPoint(center + view.transform.up * weakPoint.Radius);
            var hitRadius = Vector2.Distance(screen, edge);
            var radius = Mathf.Clamp(hitRadius, minRadius * resolution, maxRadius * resolution);

            // 마커는 최소 크기보다 작아지지 않으므로, 조준 여부는 실제로 맞는 크기로 판단한다.
            var isAimed = !blocked && !broken && ((Vector2)screen - aimPoint).sqrMagnitude <= hitRadius * hitRadius;
            aimed = Mathf.MoveTowards(aimed, isAimed ? 1f : 0f, deltaTime * 10f);
            hit = Mathf.MoveTowards(hit, 0f, deltaTime / HitDuration);
            spin = Mathf.Repeat(spin + Mathf.Lerp(spinSpeed, aimedSpinSpeed, aimed) * deltaTime, 360f);

            Draw(screen, radius, resolution, deltaTime);
            return true;
        }

        private void Draw(Vector2 screen, float radius, float resolution, float deltaTime)
        {
            var eased = 1f - Mathf.Pow(1f - appear, 3f);
            var scale = Mathf.Lerp(appearScale, 1f, eased);
            scale *= Mathf.Lerp(1f, 0.85f, aimed);
            scale *= 1f + 0.2f * hit;
            if (broken) scale *= Mathf.Lerp(1f, breakScale, 1f - (1f - closing) * (1f - closing));

            // 부서질 때 흰색으로 덮으면 조준점과 똑같아 보인다.
            var tint = broken ? aimedColor : Color.Lerp(Color.Lerp(normalColor, aimedColor, aimed), hitColor, hit * HitTint);
            tint.a *= eased * visibility * (1f - closing);

            transform.position = screen;
            graphic.enabled = !emphasized && tint.a > 0.01f;
            if (!emphasized)
            {
                graphic.SetShape(radius * scale, spin, broken ? -1f : weakPoint.BreakRatio, resolution, tint);
                return;
            }
            flare.Show(new FlareState
            {
                Radius = radius,
                Scale = resolution,
                Alpha = visibility * (broken ? 1f : 1f - closing),
                Remaining = Mathf.Abs(weakPoint.BreakRatio),
                Opening = 1f - eased,
                Aimed = aimed,
                Hit = hit,
                Breaking = broken ? closing : 0f
            }, deltaTime);
        }

        // 자기 몸에 가려질 때만 숨긴다. 앞의 다른 적에게 가려진 약점은 계속 알려주되, 쏴도 맞지 않으니 조준된 색은 켜지 않는다.
        private void UpdateOcclusion(Camera view, Vector3 center, float deltaTime)
        {
            if (!weakPoint.IsAlive) return;
            occlusionTimer -= deltaTime;
            if (occlusionTimer > 0f) return;
            occlusionTimer = OcclusionInterval;
            var owner = Physics.Linecast(view.transform.position, center, out var blocker)
                        && !blocker.collider.GetComponent<EnemyWeakPoint>()
                ? blocker.collider.GetComponentInParent<Enemy>()
                : null;
            blocked = owner;
            occluded = blocked && weakPoint.IsOwnBody(blocker.collider);
        }

        private void OnDisable() => Unbind();

        private void Unbind()
        {
            if (weakPoint is null) return;
            weakPoint.Hit -= OnHit;
            weakPoint.Broken -= OnBroken;
            weakPoint = null;
        }

        private void OnHit(EnemyWeakPoint _) => hit = 1f;
        private void OnBroken(EnemyWeakPoint _) => broken = true;
    }
}
