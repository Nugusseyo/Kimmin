using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>
    /// 이번 판에서 처음 나온 적의 이름과 대응법을 화면 왼쪽에 하나씩 차례로 보여준다.
    /// 보스는 띠로 알리므로 소개하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class EnemyIntroCard : MonoBehaviour
    {
        private readonly struct Card
        {
            public readonly string Title;
            public readonly string Tip;
            public readonly Color Color;

            public Card(string title, string tip, Color color)
            {
                Title = title;
                Tip = tip;
                Color = color;
            }
        }

        [SerializeField] internal Text title;
        [SerializeField] internal Text tip;
        [SerializeField] internal Graphic accent;
        [SerializeField] private Color normalColor = new Color(1f, 0.36f, 0.3f);
        [SerializeField] private Color eliteColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private string eliteTitle = "정예 출현!";
        [SerializeField, TextArea] private string eliteTip = "크고 단단하지만 쓰러뜨리면 골드를 많이 줍니다!";
        [SerializeField, Min(0.1f)] private float holdTime = 4f;
        [SerializeField, Min(0.01f)] private float slideTime = 0.25f;
        [Header("1080p 기준 픽셀")]
        [Tooltip("화면 왼쪽 위에서 카드 왼쪽 위까지. 전투 HUD의 설정 단추와 체력 사이")]
        [SerializeField] private Vector2 corner = new Vector2(28f, 430f);

        private readonly HashSet<EnemyData> introduced = new HashSet<EnemyData>();
        private readonly Queue<Card> waiting = new Queue<Card>();
        private WeakPointHud hud;
        private CanvasGroup group;
        private float time = float.MaxValue;
        private bool isEliteIntroduced;

        internal bool IsShowing => time < holdTime + slideTime * 2f;

        private void Awake()
        {
            hud = GetComponentInParent<WeakPointHud>();
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        private void OnEnable() => EnemyEvents.Spawned += OnSpawned;

        private void OnDisable()
        {
            EnemyEvents.Spawned -= OnSpawned;
            Forget();
        }

        private void OnSpawned(EnemySpawnedInfo info)
        {
            var data = info.Enemy.Data;
            if (data.IsBoss) return;
            if (!string.IsNullOrEmpty(data.Tip) && introduced.Add(data))
                waiting.Enqueue(new Card(data.DisplayName, data.Tip, normalColor));
            if (!info.Enemy.IsElite || isEliteIntroduced) return;
            isEliteIntroduced = true;
            waiting.Enqueue(new Card(eliteTitle, eliteTip, eliteColor));
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            if (hud.IsBattleOver) Forget();
            time += deltaTime;
            if (!IsShowing && waiting.Count > 0) Show(waiting.Dequeue());

            var shown = Mathf.Clamp01(Mathf.Min(time, holdTime + slideTime * 2f - time) / slideTime);
            group.alpha = shown;
            var view = hud.ViewCamera;
            if (shown <= 0f || !view) return;

            var scale = HudScale.Fixed(view);
            var hidden = (1f - shown) * (1f - shown) * 120f;
            transform.position = new Vector3((corner.x - hidden) * scale, view.pixelHeight - corner.y * scale, 0f);
            transform.localScale = Vector3.one * scale;
        }

        private void Show(in Card card)
        {
            title.text = card.Title;
            title.color = card.Color;
            tip.text = card.Tip;
            accent.color = card.Color;
            time = 0f;
        }

        private void Forget()
        {
            introduced.Clear();
            waiting.Clear();
            isEliteIntroduced = false;
            time = float.MaxValue;
        }
    }
}
