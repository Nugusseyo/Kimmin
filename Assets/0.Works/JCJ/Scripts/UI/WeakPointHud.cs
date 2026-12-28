using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JCJ
{
    /// <summary>
    /// 노출된 약점마다 조준 마커를 띄운다. Screen Space - Overlay 캔버스에 붙인다.
    /// 카메라와 약점이 움직인 뒤 그려야 하므로 실행 순서를 늦춘다.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(Canvas))]
    public sealed class WeakPointHud : MonoBehaviour
    {
        [SerializeField] internal EnemySpawner spawner;
        [SerializeField] internal WeakPointMarker markerPrefab;
        [Tooltip("비우면 Main Camera를 사용한다")]
        [SerializeField] internal Camera viewCamera;

        private readonly Dictionary<EnemyWeakPoint, WeakPointMarker> markers =
            new Dictionary<EnemyWeakPoint, WeakPointMarker>();
        private readonly List<EnemyWeakPoint> finished = new List<EnemyWeakPoint>();
        private PrefabPool<WeakPointMarker> pool;

        /// <summary>조준점의 화면 좌표. 무기 쪽에서 지정하지 않으면 마우스 위치를 쓴다.</summary>
        public Vector2? AimScreenPoint { get; set; }

        internal Camera ViewCamera => viewCamera ? viewCamera : viewCamera = Camera.main;
        internal Vector2 AimPoint => GetAimPoint();

        private void Awake()
        {
            pool = new PrefabPool<WeakPointMarker>(transform, 16);
            if (spawner && markerPrefab) return;
            Debug.LogError("WeakPointHud: Spawner와 Marker Prefab을 지정해야 합니다.", this);
            enabled = false;
        }

        private void OnDisable()
        {
            markers.Clear();
            pool?.ReleaseAll();
        }

        private void OnDestroy() => pool?.Dispose();

        private void LateUpdate()
        {
            if (!ViewCamera) return;

            AddMarkers();

            var aimPoint = GetAimPoint();
            foreach (var pair in markers)
                if (!pair.Value.Tick(viewCamera, aimPoint, Time.deltaTime)) finished.Add(pair.Key);

            foreach (var weakPoint in finished)
            {
                markers.Remove(weakPoint, out var marker);
                pool.Release(marker);
            }
            finished.Clear();
        }

        private void AddMarkers()
        {
            foreach (var enemy in spawner.ActiveEnemies)
            {
                if (!enemy.IsAlive || enemy.State == EnemyState.Spawning) continue;
                var weakPoints = enemy.WeakPoints;
                for (var i = 0; i < weakPoints.Count; i++)
                {
                    var weakPoint = weakPoints[i];
                    if (!weakPoint.IsAlive || markers.ContainsKey(weakPoint)) continue;
                    var marker = pool.Get(markerPrefab, Vector3.zero, Quaternion.identity);
                    marker.Bind(weakPoint);
                    markers.Add(weakPoint, marker);
                }
            }
        }

        private Vector2 GetAimPoint()
        {
            if (AimScreenPoint.HasValue) return AimScreenPoint.Value;
            var mouse = Mouse.current;
            return mouse != null ? mouse.position.ReadValue() : new Vector2(-1000f, -1000f);
        }
    }
}
