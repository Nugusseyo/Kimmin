using System.Collections.Generic;
using Kimmin.UI;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 조준경이 떠 있는 동안 적을 따라다니는 표시(약점, 체력, 말풍선, 투사체 경고)를 확대된 적의 자리로 옮긴다.
    /// 표시들이 매 프레임 제자리를 잡은 뒤에 옮겨야 하므로 실행 순서를 늦춘다.
    /// </summary>
    [DefaultExecutionOrder(1200)]
    public sealed class ScopeMarks : MonoBehaviour
    {
        // 조준경에 가려지지만 확대 화면에는 없는 표시를 치워 두는 곳
        private static readonly Vector3 Away = new Vector3(-10000f, -10000f, 0f);

        [SerializeField] private ScopeView scope;
        [Tooltip("적을 따라다니는 표시가 담긴 곳(WeakPointHud의 World Layer)")]
        [SerializeField] private RectTransform worldLayer;
        [SerializeField] private ProjectileRingGraphic rings;

        private readonly Dictionary<Transform, Vector3> moved = new Dictionary<Transform, Vector3>();
        private readonly List<WarningRing> ringCopy = new List<WarningRing>();
        private readonly List<TargetCross> crossCopy = new List<TargetCross>();

        private void LateUpdate()
        {
            if (!scope.isActiveAndEnabled)
            {
                if (moved.Count > 0) moved.Clear();
                return;
            }

            for (var i = 0; i < worldLayer.childCount; i++)
            {
                var mark = worldLayer.GetChild(i);
                if (!mark.gameObject.activeSelf) continue;
                // 이번 프레임에 스스로 자리를 잡지 않은 표시는 이미 옮겨져 있다.
                var position = mark.position;
                if (moved.TryGetValue(mark, out var last) && last == position) continue;
                if (!Magnify(position, mark.TryGetComponent<EnemyHealthBar>(out _), out var zoomed)) continue;
                mark.position = zoomed;
                moved[mark] = mark.position;
            }
            MoveRings();
        }

        // 링은 매 프레임 새로 담기므로 옮긴 자리로 다시 담는다.
        private void MoveRings()
        {
            if (rings.Rings.Count == 0 && rings.Crosses.Count == 0) return;
            ringCopy.Clear();
            ringCopy.AddRange(rings.Rings);
            crossCopy.Clear();
            crossCopy.AddRange(rings.Crosses);
            rings.Clear();
            var scale = HudScale.Follow(Camera.main);
            foreach (var cross in crossCopy)
                rings.AddCross(Magnify(cross.Center, false, out var zoomed)
                    ? new TargetCross(zoomed, cross.Radius * scope.Zoom, cross.Spread)
                    : cross, scale);
            foreach (var ring in ringCopy)
            {
                var center = Magnify(ring.Center, false, out var zoomed) ? (Vector2)zoomed : ring.Center;
                rings.Add(new WarningRing(center, ring.Radius, ring.Danger, ring.Health), scale);
            }
        }

        /// <param name="keepAbove">머리 위에 떠서 조준경을 벗어나면 치우지 않고 조준경 위쪽 안에 붙잡아 둔다</param>
        /// <returns>조준경 밖이라 옮길 필요가 없으면 false</returns>
        private bool Magnify(Vector3 position, bool keepAbove, out Vector3 zoomed)
        {
            var center = scope.Center;
            var radius = scope.Radius;
            var offset = (Vector2)position - center;
            zoomed = position;
            if (offset.sqrMagnitude > radius * radius) return false;

            offset *= scope.Zoom;
            var inner = radius * 0.8f;
            if (keepAbove && offset.y > 0f && Mathf.Abs(offset.x) < inner)
                offset.y = Mathf.Min(offset.y, Mathf.Sqrt(inner * inner - offset.x * offset.x));
            zoomed = offset.sqrMagnitude <= radius * radius ? (Vector3)(center + offset) : Away;
            return true;
        }
    }
}
