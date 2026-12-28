using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>적을 처치할 때마다 받은 골드를 머리 위에 띄운다.</summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(WeakPointHud))]
    public sealed class GoldHud : MonoBehaviour
    {
        [SerializeField] internal GoldPopup popupPrefab;
        [Tooltip("넘으면 가장 오래된 것부터 지운다")]
        [SerializeField, Min(1)] internal int maxPopups = 10;

        private readonly List<GoldPopup> popups = new List<GoldPopup>();
        private PrefabPool<GoldPopup> pool;
        private WeakPointHud hud;

        internal IReadOnlyList<GoldPopup> Popups => popups;

        private void Awake()
        {
            hud = GetComponent<WeakPointHud>();
            pool = new PrefabPool<GoldPopup>(hud.worldLayer, maxPopups);
        }

        private void OnEnable() => EnemyEvents.Killed += OnKilled;

        private void OnDisable()
        {
            EnemyEvents.Killed -= OnKilled;
            Clear();
        }

        private void OnDestroy() => pool.Dispose();

        private void OnKilled(EnemyKilledInfo info)
        {
            if (info.Gold <= 0) return;
            if (popups.Count >= maxPopups) RemoveAt(0);
            var popup = pool.Get(popupPrefab, Vector3.zero, Quaternion.identity);
            popup.transform.SetAsLastSibling();
            popup.Show(info);
            popups.Add(popup);
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            if (hud.IsBattleOver) Clear();
            var view = hud.ViewCamera;
            if (!view) return;
            for (var i = popups.Count - 1; i >= 0; i--)
                if (!popups[i].Tick(view, HudScale.Follow(view), deltaTime)) RemoveAt(i);
        }

        private void RemoveAt(int index)
        {
            var popup = popups[index];
            popups.RemoveAt(index);
            pool.Release(popup);
        }

        private void Clear()
        {
            popups.Clear();
            pool.ReleaseAll();
        }
    }
}
