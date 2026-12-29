using System.Collections.Generic;
using Kimmin.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kimmin.UI
{
    /// <summary>조작 탭의 키 설정. 칸을 고르면 새 키를 기다렸다가 바꾼다.</summary>
    public class SettingsKeys : MonoBehaviour
    {
        [SerializeField, Tooltip("GameKeys.All 순서. 위에서 아래로 채운다")] private SettingsKeyCell[] cells;
        [SerializeField, Min(1)] private int rowsPerColumn = 3;
        [SerializeField, Tooltip("키를 기다리는 동안 화면을 덮어 다른 클릭을 막는다")] private GameObject prompt;
        [SerializeField] private TMP_Text promptText;

        private SettingsTheme theme;
        private int focus = -1;
        private bool listening;
        private int startFrame, endFrame;

        /// <summary>새 키를 기다리는 중. 입력을 받은 프레임까지 true라서 같은 입력이 메뉴에 또 먹지 않는다.</summary>
        public bool IsBusy => prompt.activeSelf;

        public int Focus => focus;
        public int LastRow => rowsPerColumn - 1;

        public void Bind(SettingsScreen screen)
        {
            IReadOnlyList<GameKey> all = GameKeys.All;
            if (all.Count != cells.Length) Debug.LogError($"[SettingsKeys] 키는 {all.Count}개인데 칸은 {cells.Length}개다", this);
            for (int i = 0; i < cells.Length; i++) cells[i].Bind(screen, i, all[i]);
        }

        public void SetTheme(SettingsTheme value) => theme = value;

        public void SetFocus(int index)
        {
            focus = index;
            Refresh();
        }

        public void Refresh()
        {
            for (int i = 0; i < cells.Length; i++) cells[i].Refresh(i == focus, theme);
        }

        /// <summary>키보드로 옮긴다. 위아래로 벗어나면 그 방향(-1, 1)을 돌려준다.</summary>
        public int Move(int column, int row)
        {
            int nextRow = focus % rowsPerColumn + row;
            if (nextRow < 0 || nextRow >= rowsPerColumn) return row;
            if (row > 0 && focus + row >= cells.Length) return row; // 덜 찬 줄의 마지막 칸
            int next = focus + column * rowsPerColumn;
            if (next < 0 || next >= cells.Length) next = focus;
            next += row;
            if (next != focus && next < cells.Length) SetFocus(next);
            return 0;
        }

        public void Listen()
        {
            if (IsBusy || focus < 0) return;
            listening = true;
            startFrame = Time.frameCount;
            promptText.text = $"[{cells[focus].Key.Label}] 새로 쓸 키를 누르세요";
            prompt.SetActive(true);
        }

        /// <summary>기다리는 동안 매 프레임 부른다.</summary>
        public void Tick()
        {
            if (!listening)
            {
                if (Time.frameCount > endFrame) prompt.SetActive(false);
                return;
            }
            if (Time.frameCount <= startFrame) return; // 칸을 누른 클릭이 새 키로 잡히지 않게

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Finish();
                return;
            }
            string path = KeyNames.PressedThisFrame();
            if (path == null) return;

            SettingsKeyCell cell = cells[focus];
            GameKey swapped = GameKeys.Rebind(cell.Key, path);
            Refresh();
            cell.PlayChange();
            foreach (SettingsKeyCell other in cells)
                if (other.Key == swapped) other.PlayChange();
            Finish();
        }

        public void Cancel()
        {
            listening = false;
            prompt.SetActive(false);
        }

        private void Finish()
        {
            listening = false;
            endFrame = Time.frameCount;
        }
    }
}
