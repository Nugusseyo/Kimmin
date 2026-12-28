using System;
using System.Collections.Generic;
using DG.Tweening;
using Kimmin.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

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
        [SerializeField, Tooltip("조작 탭에서만 보이는 키 안내")] private GameObject keyGuide;
        [SerializeField, Tooltip("선택지를 전부 펼치는 목록")] private SettingsList list;

        private SettingsOption[][] pages;
        private readonly List<Vector2Int> resolutions = new();
        private int resolutionIndex, windowMode;
        private int tab, row;
        private Vector2 plateHome, sideHome;
        private float previousTimeScale = 1f;
        private CursorLockMode previousLock;
        private bool previousCursor;

        public bool IsOpen { get; private set; }

        /// <summary>열리면 true, 닫히면 false.</summary>
        public event Action<bool> OpenChanged;

        private void Awake()
        {
            plateHome = plate.anchoredPosition;
            sideHome = side.anchoredPosition;
            for (int i = 0; i < tabs.Length; i++) tabs[i].Bind(this, i);
            list.Close();
            window.SetActive(false);
        }

        // 열린 채로 씬이 바뀌어도 게임이 멈춘 상태로 남지 않게 한다
        private void OnDisable() => Close();

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (list.IsOpen) list.Close();
                else if (IsOpen) Close();
                else Open();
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
            if (vertical != 0) Select(row + vertical);
            if (horizontal != 0) StepSelected(horizontal);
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
            list.Close();
            window.SetActive(false);
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousLock;
            Cursor.visible = previousCursor;
            OpenChanged?.Invoke(false);
        }

        public void ShowTab(int index)
        {
            tab = (index + pages.Length) % pages.Length;
            for (int i = 0; i < tabs.Length; i++) tabs[i].SetSelected(i == tab);
            for (int i = 0; i < rows.Length; i++) rows[i].Bind(this, i, i < pages[tab].Length ? pages[tab][i] : null);
            keyGuide.SetActive(tab == pages.Length - 1);
            row = -1;
            Select(0);
        }

        public void Select(int index)
        {
            int count = pages[tab].Length;
            index = (index + count) % count;
            if (index == row) return;
            row = index;
            for (int i = 0; i < rows.Length; i++) rows[i].SetSelected(i == row);
        }

        public void StepSelected(int direction)
        {
            SettingsOption option = rows[row].Option;
            if (option.Kind == SettingsOptionKind.List) list.Open(option, ShowChange);
            else if (option.Step(direction)) ShowChange();
        }

        public void SetSelectedValue(int value)
        {
            if (rows[row].Option.SetValue(value)) ShowChange();
        }

        public void ResetTab()
        {
            foreach (SettingsOption option in pages[tab]) option.Reset();
            for (int i = 0; i < pages[tab].Length; i++) rows[i].Refresh();
            Punch(plate, 0.02f);
        }

        private void ShowChange()
        {
            rows[row].Refresh();
            rows[row].PlayChange();
        }

        private SettingsOption[][] BuildPages() => new[]
        {
            new SettingsOption[]
            {
                new("전체", GameSettings.MasterVolume),
                new("배경음", GameSettings.MusicVolume),
                new("효과음", GameSettings.SfxVolume),
                new("울음소리", GameSettings.VoiceVolume),
                new("다른 창에서도 소리", GameSettings.PlayInBackground),
            },
            new SettingsOption[]
            {
                new("화면 모드", SettingsOptionKind.Choice, 2, 0, () => windowMode, SetWindowMode, i => i == 0 ? "전체 화면" : "창 모드"),
                new("해상도", SettingsOptionKind.List, resolutions.Count, 0, () => resolutionIndex, SetResolution,
                    i => $"{resolutions[i].x} × {resolutions[i].y}"),
                new("화면 흔들림", GameSettings.ScreenShake),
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
