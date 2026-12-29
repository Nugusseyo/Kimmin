using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>다친 적에게 체력바를 붙이고, 보스는 상단 체력바에 연결한다.</summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(WeakPointHud))]
    public sealed class HealthBarHud : MonoBehaviour
    {
        [SerializeField] internal EnemyHealthBar barPrefab;
        [SerializeField] internal BossHealthBar bossBar;

        private readonly Dictionary<Enemy, EnemyHealthBar> bars = new Dictionary<Enemy, EnemyHealthBar>();
        private readonly List<Enemy> finished = new List<Enemy>();
        private PrefabPool<EnemyHealthBar> pool;
        private WeakPointHud hud;

        internal IReadOnlyDictionary<Enemy, EnemyHealthBar> Bars => bars;

        private void Awake()
        {
            hud = GetComponent<WeakPointHud>();
            pool = new PrefabPool<EnemyHealthBar>(hud.worldLayer, 32);
        }

        private void OnDisable() => Clear();

        private void OnDestroy() => pool.Dispose();

        private void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            var view = hud.ViewCamera;
            if (!view) return;
            var resolution = HudScale.Follow(view);

            if (hud.IsBattleOver) Clear();
            else AddBars();
            foreach (var pair in bars)
                if (!pair.Value.Tick(view, resolution, deltaTime)) finished.Add(pair.Key);
            foreach (var enemy in finished)
            {
                bars.Remove(enemy, out var bar);
                pool.Release(bar);
            }
            finished.Clear();

            bossBar.Tick(view, deltaTime);
        }

        private void Clear()
        {
            bars.Clear();
            pool.ReleaseAll();
            bossBar.Unbind();
        }

        private void AddBars()
        {
            foreach (var enemy in hud.spawner.ActiveEnemies)
            {
                if (!enemy.IsAlive) continue;
                if (enemy.Data.IsBoss)
                {
                    if (!bossBar.HasLivingBoss) bossBar.Bind(enemy);
                    continue;
                }
                if (!enemy.DamagedRecently || bars.ContainsKey(enemy)) continue;
                var bar = pool.Get(barPrefab, Vector3.zero, Quaternion.identity);
                bar.Bind(enemy);
                bars.Add(enemy, bar);
            }
        }
    }
}
