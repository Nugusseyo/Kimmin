using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>플레이어에게 다가온 투사체를 가까운 것부터 골라 위험 표시를 그리게 한다.</summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(WeakPointHud))]
    public sealed class ProjectileWarningHud : MonoBehaviour
    {
        [SerializeField] internal ProjectileRingGraphic rings;
        [Tooltip("이만큼 날아온 뒤부터 표시한다(0~1). 1이면 맞는다")]
        [SerializeField, Range(0, 0.99f)] internal float showFrom = 0.45f;
        [SerializeField, Min(1)] internal int maxShown = 5;
        [Header("1080p 기준 픽셀")]
        [SerializeField, Min(1)] private float minRadius = 26f;
        [SerializeField, Min(1)] private float maxRadius = 110f;
        [Header("과녁을 조준하는 표시")]
        [Tooltip("투사체 크기 1일 때 과녁의 반지름(m)")]
        [SerializeField, Min(0.01f)] private float targetRadius = 0.28f;
        [Tooltip("1초에 좁혔다 넓히는 횟수")]
        [SerializeField, Min(0)] private float crossFrequency = 2f;

        private readonly List<EnemyProjectile> nearest = new List<EnemyProjectile>();
        private WeakPointHud hud;

        /// <summary>지금 표시하는 투사체. 곧 맞을 것부터.</summary>
        internal IReadOnlyList<EnemyProjectile> Nearest => nearest;

        private void Awake() => hud = GetComponent<WeakPointHud>();

        private void OnDisable()
        {
            nearest.Clear();
            rings.Clear();
        }

        private void LateUpdate() => Tick();

        internal void Tick()
        {
            nearest.Clear();
            rings.Clear();
            var view = hud.ViewCamera;
            if (!view || hud.IsBattleOver) return;

            foreach (var projectile in hud.spawner.ActiveProjectiles)
            {
                Consider(projectile);
                AddCross(view, projectile);
            }
            foreach (var projectile in nearest) AddRing(view, projectile);
        }

        // 과녁이 있는 투사체에는 날아오는 내내 조준 표시를 띄운다.
        private void AddCross(Camera view, EnemyProjectile projectile)
        {
            if (!projectile.IsAlive || !projectile.hasTarget) return;
            var center = projectile.transform.position;
            var screen = view.WorldToScreenPoint(center);
            if (screen.z <= view.nearClipPlane) return;

            var size = targetRadius * projectile.transform.lossyScale.x;
            var edge = view.WorldToScreenPoint(center + view.transform.right * size);
            var radius = Vector2.Distance(screen, edge);
            // 함께 날아오는 것들이 똑같이 움직이지 않게 출발 위치로 박자를 어긋낸다.
            var phase = projectile.Phase;
            var spread = 0.5f - 0.5f * Mathf.Cos((Time.time * crossFrequency + phase) * Mathf.PI * 2f);
            rings.AddCross(new TargetCross(screen, radius, spread), HudScale.Follow(view));
        }

        private void Consider(EnemyProjectile projectile)
        {
            if (!projectile.IsAlive || projectile.Progress < showFrom) return;
            var index = nearest.Count;
            while (index > 0 && nearest[index - 1].Progress < projectile.Progress) index--;
            if (index >= maxShown) return;
            nearest.Insert(index, projectile);
            if (nearest.Count > maxShown) nearest.RemoveAt(maxShown);
        }

        private void AddRing(Camera view, EnemyProjectile projectile)
        {
            var center = projectile.transform.position;
            var screen = view.WorldToScreenPoint(center);
            if (screen.z <= view.nearClipPlane) return;

            var scale = HudScale.Follow(view);
            var size = projectile.transform.localScale.x;
            var edge = view.WorldToScreenPoint(center + view.transform.right * (size * 0.5f));
            var radius = Mathf.Clamp(edge.x - screen.x, minRadius * scale, maxRadius * scale);
            // 크기가 1보다 크면 여러 발을 맞혀야 하는 투사체라 처음부터 남은 체력을 보여준다.
            var health = size > 1f || projectile.HealthRatio < 1f ? projectile.HealthRatio : -1f;
            rings.Add(new WarningRing(screen, radius, Mathf.InverseLerp(showFrom, 1f, projectile.Progress), health),
                scale);
        }
    }
}
