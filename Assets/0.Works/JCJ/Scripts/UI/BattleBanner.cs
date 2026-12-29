using UnityEngine;
using UnityEngine.UI;

namespace JCJ
{
    /// <summary>웨이브 시작, 보스 경고와 격파를 알리는 띠.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BattleBanner : MonoBehaviour
    {
        [SerializeField] internal Text title;
        [SerializeField] internal Text subtitle;
        [SerializeField] internal Graphic back;
        [SerializeField] private Color waveColor = new Color(0.07f, 0.08f, 0.13f, 0.82f);
        [SerializeField] private Color warningColor = new Color(0.72f, 0.05f, 0.08f, 0.82f);
        [SerializeField] private Color enrageColor = new Color(0.85f, 0.28f, 0.04f, 0.86f);
        [SerializeField] private Color victoryColor = new Color(0.1f, 0.42f, 0.62f, 0.82f);
        [SerializeField, Min(0.01f)] private float openTime = 0.18f;
        [SerializeField, Min(0.01f)] private float closeTime = 0.3f;
        [Tooltip("보스가 쓰러져 땅에 닿은 뒤에 격파를 알리도록 기다리는 시간")]
        [SerializeField, Min(0)] private float victoryDelay = 1f;
        [Header("1080p 기준 픽셀")]
        [Tooltip("화면 위에서 띠 가운데까지. 보스 체력바 자리라서 보스 얼굴과 전투 HUD를 가리지 않는다")]
        [SerializeField, Min(0)] private float top = 200f;
        [Tooltip("글자가 스쳐 지나가는 거리(한쪽)")]
        [SerializeField, Min(0)] private float slide = 300f;

        private WeakPointHud hud;
        private CanvasGroup group;
        private float holdTime;
        private float time = float.MaxValue;
        private bool isBossFight;
        private bool restQueued;

        internal bool IsShowing => time < openTime + holdTime + closeTime;

        private void Awake()
        {
            hud = GetComponentInParent<WeakPointHud>();
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        private void OnEnable()
        {
            hud.director.WaveChanged += OnWaveChanged;
            hud.director.RestStarted += OnRestStarted;
            hud.director.WaveHoldStarted += OnWaveHoldStarted;
            EnemyEvents.BossMoment += OnBossMoment;
            EnemyEvents.Killed += OnKilled;
        }

        private void OnDisable()
        {
            hud.director.WaveChanged -= OnWaveChanged;
            hud.director.RestStarted -= OnRestStarted;
            hud.director.WaveHoldStarted -= OnWaveHoldStarted;
            EnemyEvents.BossMoment -= OnBossMoment;
            EnemyEvents.Killed -= OnKilled;
            time = float.MaxValue;
            restQueued = false;
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            if (hud.IsBattleOver)
            {
                isBossFight = false;
                restQueued = false;
                time = float.MaxValue;
            }
            else if (restQueued && !IsShowing)
            {
                restQueued = false;
                ShowRest();
            }
            group.alpha = IsShowing ? 1f - Mathf.Clamp01((time - openTime - holdTime) / closeTime) : 0f;
            var view = hud.ViewCamera;
            if (!IsShowing || !view) return;

            time += deltaTime;
            var scale = HudScale.Fixed(view);
            transform.position = new Vector3(view.pixelWidth * 0.5f, view.pixelHeight - top * scale, 0f);
            transform.localScale = new Vector3(scale, scale * Mathf.Clamp01(time / openTime), 1f);

            // 글자가 빠르게 들어와 가운데서 천천히 흐르다가 빠르게 나간다.
            var along = Mathf.Clamp01(time / (openTime + holdTime + closeTime)) * 2f - 1f;
            var position = title.rectTransform.anchoredPosition;
            position.x = -slide * (0.12f * along + 0.88f * Mathf.Pow(along, 5f));
            title.rectTransform.anchoredPosition = position;
        }

        // 보스가 나오면 이 자리를 보스 경고와 체력바가 쓰므로 웨이브는 알리지 않는다.
        private void OnWaveChanged(int wave)
        {
            if (!isBossFight)
                Show($"웨이브 {wave}", wave == 1 ? "바리케이드를 지켜라!" : "시위대가 더 몰려온다!", 1f, waveColor);
        }

        private void OnBossMoment(BossMomentInfo info)
        {
            if (info.Moment == BossMoment.Incoming)
            {
                isBossFight = true;
                Show($"경고! {info.Data.DisplayName} 접근", "퍼리 반대! 퍼리 반대! 퍼리 반대!", 2.5f, warningColor);
                return;
            }
            if (info.Moment != BossMoment.Enraged) return;
            Show("방패줄!", "진격!", 2.2f, enrageColor);
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            if (!info.Data.IsBoss) return;
            Show($"{info.Data.DisplayName} 격파!", $"골드 +{info.Gold}", 2.2f, victoryColor);
            time = -victoryDelay;
        }

        private void OnWaveHoldStarted()
        {
            if (!isBossFight)
                Show("남은 적", "모두 쓰러뜨려라", 1.6f, waveColor);
        }

        private void OnRestStarted()
        {
            // 웨이브 Clear는 바로 띄운다. 보스 격파 띠가 남아 있으면 그게 끝난 뒤에 휴식을 알린다.
            if (!hud.director.IsBossRest)
            {
                restQueued = false;
                ShowRest();
                return;
            }
            if (IsShowing) restQueued = true;
            else ShowRest();
        }

        private void ShowRest()
        {
            if (hud.director.IsBossRest) Show("휴식", "적이 물러난다", 1.4f, waveColor);
            else Show($"{hud.director.Wave}웨이브 Clear", "", 0.8f, victoryColor);
        }

        private void Show(string message, string detail, float hold, Color color)
        {
            title.text = message;
            subtitle.text = detail;
            back.color = color;
            holdTime = hold;
            time = 0f;
        }
    }
}
