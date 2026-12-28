using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Kimmin.UI
{
    /// <summary>선택지를 한꺼번에 펼쳐 보여주는 목록. 바깥을 누르면 바꾸지 않고 닫힌다.</summary>
    public class SettingsList : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private TMP_Text title;
        [SerializeField, Tooltip("칸이 놓이는 영역")] private RectTransform area;
        [SerializeField, Tooltip("복제해서 쓰는 칸. 꺼 둔다")] private SettingsListItem template;
        [SerializeField, Min(1)] private int columns = 2;
        [SerializeField] private float maxRowHeight = 58f;

        private readonly List<SettingsListItem> items = new();
        private Action chosen;
        private Color accent;
        private SettingsOption option;
        private int rowsPerColumn, focus;

        public bool IsOpen => gameObject.activeSelf;

        /// <param name="onChosen">다른 값을 골랐을 때만 불린다.</param>
        public void Open(SettingsOption target, Color currentColor, Action onChosen)
        {
            accent = currentColor;
            option = target;
            chosen = onChosen;
            title.text = target.Label;
            focus = target.Value;

            rowsPerColumn = Mathf.CeilToInt((float)target.Count / columns);
            float height = Mathf.Min(maxRowHeight, area.rect.height / rowsPerColumn);
            float width = area.rect.width / columns;
            while (items.Count < target.Count) items.Add(Instantiate(template, area));
            for (int i = 0; i < items.Count; i++)
            {
                bool used = i < target.Count;
                items[i].gameObject.SetActive(used);
                if (!used) continue;
                RectTransform rect = (RectTransform)items[i].transform;
                rect.sizeDelta = new Vector2(width - 8f, height - 4f);
                rect.anchoredPosition = new Vector2(i / rowsPerColumn * width, -(i % rowsPerColumn) * height);
                items[i].Bind(this, i, target.TextAt(i));
            }
            gameObject.SetActive(true);
            Refresh();

            panel.DOKill(true);
            panel.localScale = Vector3.one * 0.85f;
            panel.DOScale(1f, 0.16f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);
        }

        public void Close() => gameObject.SetActive(false);

        public void Focus(int index)
        {
            if (index == focus || index < 0 || index >= option.Count) return;
            focus = index;
            Refresh();
        }

        /// <summary>키보드로 옮긴다. 세로는 끝에서 처음으로 돌고, 가로는 옆 열의 같은 높이로 간다.</summary>
        public void Move(int column, int row)
        {
            if (row != 0) Focus((focus + row + option.Count) % option.Count);
            if (column == 0) return;
            int next = focus + column * rowsPerColumn;
            // 마지막 열이 짧으면 그 열의 끝 칸으로 간다
            if (next >= option.Count && focus / rowsPerColumn < (option.Count - 1) / rowsPerColumn) next = option.Count - 1;
            Focus(next);
        }

        public void ChooseFocused() => Choose(focus);

        public void Choose(int index)
        {
            Close();
            if (option.SetValue(index)) chosen?.Invoke();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.pointerPressRaycast.gameObject == gameObject) Close(); // 판의 빈 곳을 누른 것은 무시한다
        }

        private void Refresh()
        {
            for (int i = 0; i < option.Count; i++) items[i].SetState(i == option.Value, i == focus, accent);
        }
    }
}
