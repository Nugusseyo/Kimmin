using System;
using System.Collections.Generic;
using DG.Tweening;
using Kimmin.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>
    /// 세팅 화면. Esc로 열고 닫으며, 열려 있는 동안 게임을 멈춘다. 항목을 더하려면 BuildPages만 고치면 된다.
    /// </summary>
    public class SettingsScreen : MonoBehaviour
    {
        [SerializeField, Tooltip("Esc로 켜고 끄는 부분")] private GameObject window;
        [SerializeField] private CanvasGroup dim;
        [SerializeField] private RectTransform plate;
        [SerializeField] private RectTransform side;
        [SerializeField] private SettingsTab[] tabs;
        [SerializeField] private SettingsRow[] rows;
        [SerializeField, Tooltip("조작 탭에서만 보이는 키 설정")] private SettingsKeys keyGrid;
        [SerializeField] private SettingsPreview preview;
        [SerializeField, Tooltip("선택지를 전부 펼치는 목록")] private SettingsList list;

        [Header("타이틀로 나가기")]
        [SerializeField, Tooltip("타이틀 씬에서는 숨긴다")] private SettingsExitButton exitButton;
        [SerializeField, Tooltip("다른 씬으로 넘어갈 때 화면을 덮는 판")] private RectTransform cover;
        [SerializeField, Tooltip("빌드 설정에도 들어 있어야 한다")] private string titleScene = "Title";

        [Header("탭마다 바뀌는 색")]
        [SerializeField, Tooltip("탭 순서대로")] private SettingsTheme[] themes;
        [SerializeField] private Image slab;
        [SerializeField] private Image claw;

        private SettingsOption[][] pages;
        private readonly List<Vector2Int> resolutions = new();
        private int resolutionIndex, windowMode;
        private int tab, row;
        private Vector2 plateHome, sideHome;
        private float previousTimeScale = 1f;
        private CursorLockMode previousLock;
        private bool previousCursor;
        private bool leaving;

        public bool IsOpen { get; private set; }

        /// <summary>상점처럼 Esc로 닫는 화면이 떠 있는 동안 꺼 둔다. 톱니로는 계속 열 수 있다.</summary>
        public bool OpensWithEsc { get; set; } = true;

        /// <summary>열리면 true, 닫히면 false.</summary>
        public event Action<bool> OpenChanged;

        private void Awake()
        {
            plateHome = plate.anchoredPosition;
            sideHome = side.anchoredPosition;
            for (int i = 0; i < tabs.Length; i++) tabs[i].Bind(this, i);
            keyGrid.Bind(this);
            keyGrid.Cancel();
            list.Close();
            exitButton.gameObject.SetActive(gameObject.scene.name != titleScene);
            cover.gameObject.SetActive(false);
            window.SetActive(false);
        }

        // 열린 채로 씬이 바뀌어도 게임이 멈춘 상태로 남지 않게 한다
        private void OnDisable() => Close();

        private void Update()
        {
            if (leaving) return;
            Keyboard keys = Keyboard.current;
            if (keyGrid.IsBusy)
            {
                keyGrid.Tick();
                return;
            }
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (list.IsOpen) list.Close();
                else if (IsOpen) Close();
                else if (OpensWithEsc) Open();
                return;
            }
            if (!IsOpen) return;

            bool confirm = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
            int vertical = Pressed(keys.downArrowKey, keys.sKey) - Pressed(keys.upArrowKey, keys.wKey);
            int horizontal = Pressed(keys.rightArrowKey, keys.dKey) - Pressed(keys.leftArrowKey, keys.aKey);
            if (list.IsOpen)
            {
                if (confirm) list.ChooseFocused();
                else if (vertical != 0 || horizontal != 0) list.Move(horizontal, vertical);
                return;
            }

            if (keys.qKey.wasPressedThisFrame) ShowTab(tab - 1);
            if (keys.eKey.wasPressedThisFrame) ShowTab(tab + 1);
            if (keys.rKey.wasPressedThisFrame) ResetTab();
            if (row < 0) // 키 설정 칸을 고르고 있다
            {
                if (confirm) ListenKey();
                else if (vertical != 0 || horizontal != 0)
                {
                    int left = keyGrid.Move(horizontal, vertical);
                    if (left != 0) Select(left > 0 ? 0 : pages[tab].Length - 1);
                }
                return;
            }
            if (vertical != 0) Select(row + vertical);
            else if (horizontal != 0) StepSelected(horizontal);
            else if (confirm && rows[row].Option.Kind != SettingsOptionKind.Gauge) StepSelected(1);
        }

        private static int Pressed(KeyControl a, KeyControl b) => a.wasPressedThisFrame || b.wasPressedThisFrame ? 1 : 0;

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            previousTimeScale = Time.timeScale;
            previousLock = Cursor.lockState;
            previousCursor = Cursor.visible;
            Time.timeScale = 0f;
            GameKeys.SetEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            ReadScreen();
            pages = BuildPages(); // 모니터가 바뀌면 고를 수 있는 해상도도 달라진다
            window.SetActive(true);
            ShowTab(0);

            dim.DOKill();
            dim.alpha = 0f;
            dim.DOFade(1f, 0.15f).SetUpdate(true).SetLink(gameObject);
            SlideIn(plate, plateHome, -1500f);
            SlideIn(side, sideHome, 1000f);
            OpenChanged?.Invoke(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GameSettings.Save();
            GameKeys.SetEnabled(true);
            keyGrid.Cancel();
            preview.StopAll();
            list.Close();
            window.SetActive(false);
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousLock;
            Cursor.visible = previousCursor;
            OpenChanged?.Invoke(false);
        }

        /// <summary>하던 판을 버리고 타이틀로 간다. 멈춘 시간은 씬이 바뀌며 닫힐 때 풀린다.</summary>
        public void ExitToTitle()
        {
            if (!IsOpen || leaving) return;
            if (!Application.CanStreamedLevelBeLoaded(titleScene))
            {
                Debug.LogError($"[SettingsScreen] '{titleScene}' 씬을 열 수 없다. 빌드 설정에 넣었는지 볼 것", this);
                return;
            }
            leaving = true;
            cover.gameObject.SetActive(true);
            cover.anchoredPosition = Vector2.left * cover.rect.width;
            cover.DOAnchorPosX(0f, 0.45f).SetEase(Ease.InOutCubic).SetUpdate(true).SetLink(cover.gameObject)
                .OnComplete(() => SceneManager.LoadScene(titleScene));
        }

        public void ShowTab(int index)
        {
            tab = (index + pages.Length) % pages.Length;
            slab.sprite = Theme.slab;
            claw.color = Theme.accent;
            keyGrid.SetTheme(Theme);
            exitButton.Refresh();
            for (int i = 0; i < tabs.Length; i++) tabs[i].SetSelected(i == tab, Theme);
            for (int i = 0; i < rows.Length; i++) rows[i].Bind(this, i, i < pages[tab].Length ? pages[tab][i] : null, Theme);
            keyGrid.gameObject.SetActive(HasKeys);
            row = -1;
            Select(0);
        }

        public void Select(int index)
        {
            int count = pages[tab].Length;
            if (HasKeys && (index < 0 || index >= count))
            {
                FocusKey(index < 0 ? keyGrid.LastRow : 0);
                return;
            }
            index = (index + count) % count;
            if (index == row) return;
            row = index;
            if (HasKeys) keyGrid.SetFocus(-1);
            for (int i = 0; i < rows.Length; i++) rows[i].SetSelected(i == row);
        }

        public SettingsTheme Theme => themes[tab];

        // 키 설정은 마지막 탭(조작)에만 있다
        private bool HasKeys => tab == pages.Length - 1;

        public void FocusKey(int index)
        {
            if (row < 0 && keyGrid.Focus == index) return;
            if (row >= 0) rows[row].SetSelected(false);
            row = -1;
            keyGrid.SetFocus(index);
        }

        public void ListenKey() => keyGrid.Listen();

        public void StopShake() => preview.StopShake();

        public void StepSelected(int direction)
        {
            SettingsOption option = rows[row].Option;
            if (option.Kind == SettingsOptionKind.List) list.Open(option, Theme.accent, ShowChange);
            else if (option.Step(direction)) ShowChange();
        }

        public void SetSelectedValue(int value)
        {
            if (rows[row].Option.SetValue(value)) ShowChange();
        }

        public void ResetTab()
        {
            SettingsOption firstChanged = null;
            foreach (SettingsOption option in pages[tab])
            {
                int before = option.Value;
                option.Reset();
                if (option.Value != before) firstChanged ??= option;
            }
            firstChanged?.Preview(); // 여러 개가 바뀌어도 소리가 겹치지 않게 하나만
            for (int i = 0; i < pages[tab].Length; i++) rows[i].Refresh();
            if (HasKeys)
            {
                GameKeys.ResetAll();
                keyGrid.Refresh();
            }
            Punch(plate, 0.02f);
        }

        private void ShowChange()
        {
            rows[row].Refresh();
            rows[row].PlayChange();
            rows[row].Option.Preview();
        }

        private SettingsOption[][] BuildPages() => new[]
        {
            new SettingsOption[]
            {
                new("전체", GameSettings.MasterVolume, preview.PlayMaster),
                new("배경음", GameSettings.MusicVolume, preview.PlayMusic),
                new("효과음", GameSettings.SfxVolume, preview.PlaySfx),
                new("다른 창에서도 소리", GameSettings.PlayInBackground),
            },
            new SettingsOption[]
            {
                new("화면 모드", SettingsOptionKind.Choice, 2, 0, () => windowMode, SetWindowMode, i => i == 0 ? "전체 화면" : "창 모드"),
                new("해상도", SettingsOptionKind.List, resolutions.Count, 0, () => resolutionIndex, SetResolution,
                    i => $"{resolutions[i].x} × {resolutions[i].y}"),
                new("화면 흔들림", GameSettings.ScreenShake, preview.PlayShake),
                new("데미지 숫자", GameSettings.DamageNumbers),
                new("수직 동기화", GameSettings.VSync),
            },
            new SettingsOption[]
            {
                new("마우스 감도", GameSettings.MouseSensitivity),
                new("조준 감도", GameSettings.AimSensitivity),
                new("상하 반전", GameSettings.InvertY),
            },
        };

        private void ReadScreen()
        {
            resolutions.Clear();
            // 주사율만 다른 같은 크기는 하나로 합친다
            foreach (Resolution r in Screen.resolutions)
            {
                Vector2Int size = new(r.width, r.height);
                if (!resolutions.Contains(size)) resolutions.Add(size);
            }
            Vector2Int current = new(Screen.width, Screen.height);
            if (!resolutions.Contains(current)) resolutions.Add(current);
            resolutions.Sort((a, b) => a.x != b.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y)); // 큰 것부터
            resolutionIndex = resolutions.IndexOf(current);
            windowMode = Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : 0;
        }

        private void SetWindowMode(int value)
        {
            windowMode = value;
            ApplyScreen();
        }

        private void SetResolution(int value)
        {
            resolutionIndex = value;
            ApplyScreen();
        }

        private void ApplyScreen()
        {
            Vector2Int size = resolutions[resolutionIndex];
            Screen.SetResolution(size.x, size.y, windowMode == 1 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        }

        private static void SlideIn(RectTransform target, Vector2 home, float offset)
        {
            target.DOKill(true);
            target.anchoredPosition = home + Vector2.right * offset;
            target.DOAnchorPos(home, 0.28f).SetEase(Ease.OutBack, 0.9f).SetUpdate(true).SetLink(target.gameObject);
        }

        private static void Punch(RectTransform target, float strength)
        {
            target.DOKill(true);
            target.DOPunchScale(Vector3.one * strength, 0.2f, 7, 0.6f).SetUpdate(true).SetLink(target.gameObject);
        }
    }
}
