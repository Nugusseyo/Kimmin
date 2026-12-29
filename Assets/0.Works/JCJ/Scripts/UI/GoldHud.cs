using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>적을 처치할 때마다 받은 골드를 머리 위에 띄우고, 골드 표기가 있으면 그리로 날려 보낸다.</summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(WeakPointHud))]
    public sealed class GoldHud : MonoBehaviour
    {
        [SerializeField] internal GoldPopup popupPrefab;
        [Tooltip("넘으면 가장 오래된 것부터 지운다")]
        [SerializeField, Min(1)] internal int maxPopups = 10;
        [Tooltip("날아가기 전까지 머리 위에 떠 있는 시간(초)")]
        [SerializeField, Min(0.01f)] internal float launchDelay = 0.7f;
        [Tooltip("한꺼번에 처치했을 때 차례로 날아가는 간격(초)")]
        [SerializeField, Min(0)] private float launchGap = 0.06f;

        private readonly List<GoldPopup> popups = new List<GoldPopup>();
        private PrefabPool<GoldPopup> pool;
        private WeakPointHud hud;
        private float untilLastLaunch;

        internal IReadOnlyList<GoldPopup> Popups => popups;

        /// <summary>골드가 날아갈 화면 위 표기(Overlay 캔버스). 비어 있으면 제자리에서 사라진다.</summary>
        public RectTransform Wallet { get; set; }

        /// <summary>아직 골드 표기에 닿지 않은 골드.</summary>
        public int Flying
        {
            get
            {
                var sum = 0;
                foreach (var popup in popups) sum += popup.Gold;
                return sum;
            }
        }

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
            untilLastLaunch = Mathf.Max(launchDelay, untilLastLaunch + launchGap);
            popup.Show(info, untilLastLaunch);
            popups.Add(popup);
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            untilLastLaunch = Mathf.Max(0f, untilLastLaunch - deltaTime);
            if (hud.IsBattleOver) Clear();
            var view = hud.ViewCamera;
            if (!view) return;
            var wallet = Wallet ? (Vector2)Wallet.position : (Vector2?)null;
            for (var i = popups.Count - 1; i >= 0; i--)
                if (!popups[i].Tick(view, HudScale.Follow(view), wallet, deltaTime)) RemoveAt(i);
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
