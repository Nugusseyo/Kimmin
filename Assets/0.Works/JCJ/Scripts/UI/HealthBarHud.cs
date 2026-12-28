using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>다친 적에게 체력바를 붙이고, 보스는 상단 체력바에 연결한다.</summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(WeakPointHud))]
    public sealed class HealthBarHud : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;

        [SerializeField] internal EnemyHealthBar barPrefab;
        [SerializeField] internal BossHealthBar bossBar;
        [SerializeField] internal BossBanner bossBanner;

        private readonly Dictionary<Enemy, EnemyHealthBar> bars = new Dictionary<Enemy, EnemyHealthBar>();
        private readonly List<Enemy> finished = new List<Enemy>();
        private PrefabPool<EnemyHealthBar> pool;
        private WeakPointHud hud;

        private void Awake()
        {
            hud = GetComponent<WeakPointHud>();
            pool = new PrefabPool<EnemyHealthBar>(transform, 32);
        }

        private void OnDisable()
        {
            bars.Clear();
            pool.ReleaseAll();
        }

        private void OnDestroy() => pool.Dispose();

        private void LateUpdate()
        {
            var view = hud.ViewCamera;
            if (!view || !hud.spawner) return;
            var resolution = view.pixelHeight / ReferenceHeight;

            AddBars();
            foreach (var pair in bars)
                if (!pair.Value.Tick(view, resolution, Time.deltaTime)) finished.Add(pair.Key);
            foreach (var enemy in finished)
            {
                bars.Remove(enemy, out var bar);
                pool.Release(bar);
            }
            finished.Clear();

            if (bossBar) bossBar.Tick(view, resolution, Time.deltaTime);
            if (bossBanner) bossBanner.Tick(view, resolution, Time.deltaTime);
        }

        private void AddBars()
        {
            foreach (var enemy in hud.spawner.ActiveEnemies)
            {
                if (!enemy.IsAlive) continue;
                if (enemy.Data.IsBoss && bossBar)
                {
                    if (bossBar.HasBoss) continue;
                    bossBar.Bind(enemy);
                    if (bossBanner) bossBanner.Show(enemy.Data.DisplayName);
                    continue;
                }
                if (!barPrefab || !enemy.DamagedRecently || bars.ContainsKey(enemy)) continue;
                var bar = pool.Get(barPrefab, Vector3.zero, Quaternion.identity);
                bar.Bind(enemy);
                bars.Add(enemy, bar);
            }
        }
    }
}
