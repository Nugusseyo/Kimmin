using Cysharp.Threading.Tasks;
using DG.Tweening;
using JCJ.Ranking;
using Kimmin.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>최장 생존, 최다 골드, 최다 데미지, 최다 킬 순위와 내 기록을 보여준다. 이름도 여기서 바꾼다. 게임이 멈춰 있어도 움직인다.</summary>
    public sealed class RankingScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup dim;
        [SerializeField] private RectTransform plate;
        [SerializeField] private RectTransform side;
        [SerializeField, Tooltip("RankingKind 순서대로")] private RankingTab[] tabs;
        [SerializeField, Tooltip("1위부터")] private RankingRow[] rows;
        [SerializeField, Tooltip("받는 중이거나 기록이 없을 때 나온다")] private TMP_Text message;
        [SerializeField, Tooltip("온라인 순위인지, 이 PC의 기록인지")] private TMP_Text sourceText;

        [Header("내 기록")]
        [SerializeField] private TMP_Text captionText;
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_InputField nameField;
        [SerializeField, Tooltip("고른 색으로 물드는 이름표")] private Image nameCard;
        [SerializeField] private RankingSwatch[] swatches;
        [SerializeField, Tooltip("고를 수 있는 색. 순서가 기록에 남으므로 뒤에만 더한다")] private Color[] playerColors;

        [Header("탭마다 바뀌는 것")]
        [SerializeField, Tooltip("탭 순서대로")] private SettingsTheme[] themes;
        [SerializeField, Tooltip("탭 순서대로")] private string[] captions;
        [SerializeField] private Image slab;
        [SerializeField] private Image claw;

        private Behaviour host;
        private SettingsScreen settings;
        private bool settingsHadEsc;
        private int tab;
        private int mineRow = -1;
        private int request; // 탭을 빨리 넘기면 늦게 온 앞의 답을 버린다
        private bool typing;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                tabs[i].Bind(() => ShowTab(index));
            }
            for (var i = 0; i < swatches.Length; i++)
            {
                var index = i;
                swatches[i].Bind(playerColors[i], () => ChangePlayer(nameField.text, index));
            }
            JJM.UI.UiClickSound.Connect(gameObject);
            nameField.characterLimit = Rankings.MaxNameLength;
            nameField.onEndEdit.AddListener(entered => ChangePlayer(entered, Rankings.Player.Color));
        }

        /// <param name="caller">열린 동안 키 입력을 멈출 화면. 없으면 null</param>
        public void Open(Behaviour caller = null)
        {
            if (IsOpen) return;
            IsOpen = true;
            host = caller;
            if (host) host.enabled = false;
            settings = FindAnyObjectByType<SettingsScreen>();
            if (settings)
            {
                settingsHadEsc = settings.OpensWithEsc;
                settings.OpensWithEsc = false;
            }
            gameObject.SetActive(true);
            ShowPlayer();
            ShowTab(0);

            dim.DOFade(1f, 0.15f).From(0f).SetUpdate(true).SetLink(gameObject);
            Slide(plate, -1300f);
            Slide(side, 1000f);
        }

        public void Close() => IsOpen = false;

        private void Update()
        {
            var keys = Keyboard.current;
            // 이름을 쓰는 동안의 Esc와 글자는 입력칸이 쓴다.
            if (typing || nameField.isFocused || keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) Close();
            else if (keys.eKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) ShowTab(tab + 1);
            else if (keys.qKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) ShowTab(tab - 1);
        }

        // 닫은 Esc가 뒤의 화면에 또 먹지 않게, 다른 Update가 모두 끝난 뒤에 돌려준다.
        private void LateUpdate()
        {
            typing = nameField.isFocused;
            if (IsOpen) return;
            if (host) host.enabled = true;
            if (settings) settings.OpensWithEsc = settingsHadEsc;
            request++;
            gameObject.SetActive(false);
        }

        private void ShowTab(int index)
        {
            tab = (index + tabs.Length) % tabs.Length;
            var theme = themes[tab];
            for (var i = 0; i < tabs.Length; i++) tabs[i].SetSelected(i == tab, theme);
            slab.sprite = theme.slab;
            claw.color = theme.accent;
            captionText.text = captions[tab];
            Load().Forget();
        }

        private async UniTaskVoid Load()
        {
            var mine = ++request;
            mineRow = -1;
            foreach (var row in rows) row.Hide();
            message.text = "불러오는 중…";
            message.gameObject.SetActive(true);
            sourceText.text = rankText.text = scoreText.text = "";

            var page = await Rankings.Load((RankingKind)tab, rows.Length);
            if (!this || mine != request) return;
            Show(page);
        }

        private void Show(RankingPage page)
        {
            for (var i = 0; i < rows.Length && i < page.Top.Count; i++)
            {
                var entry = page.Top[i];
                rows[i].Show(entry, Format(entry.Score), ColorOf(entry.Player), i * 0.04f);
                if (entry.IsMine) mineRow = i;
            }
            message.text = "아직 기록이 없다.\n첫 기록의 주인이 되어 보자!";
            message.gameObject.SetActive(page.Top.Count == 0);
            sourceText.text = page.IsOnline ? "온라인 순위" : "이 PC의 기록";
            rankText.text = page.Mine is { } own ? $"{own.Rank}위" : "기록 없음";
            scoreText.text = page.Mine is { } record ? Format(record.Score) : "";
        }

        private string Format(double score)
        {
            if ((RankingKind)tab != RankingKind.Survival) return System.Math.Floor(score).ToString("N0");
            var seconds = (int)score;
            return $"{seconds / 60}:{seconds % 60:00}";
        }

        private void ChangePlayer(string entered, int color)
        {
            Rankings.ChangePlayer(entered, color).Forget();
            ShowPlayer();
        }

        private void ShowPlayer()
        {
            var player = Rankings.Player;
            var color = ColorOf(player);
            nameField.SetTextWithoutNotify(player.Name);
            nameCard.color = color;
            for (var i = 0; i < swatches.Length; i++) swatches[i].SetSelected(i == player.Color);
            if (mineRow >= 0) rows[mineRow].Paint(player.Name, color);
        }

        // 새 버전에서 더한 색을 고른 사람도 볼 수 있게, 모르는 색은 첫 색으로 보여 준다.
        private Color ColorOf(RankingPlayer player) =>
            playerColors[player.Color >= 0 && player.Color < playerColors.Length ? player.Color : 0];

        private static void Slide(RectTransform part, float from)
        {
            part.DOKill(true);
            part.DOAnchorPosX(from, 0.35f).From(true).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(part.gameObject);
        }
    }
}
