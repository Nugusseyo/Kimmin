using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kimmin.UI
{
    public class SettingsTab : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private Image card;
        [SerializeField] private TMP_Text label;
        [SerializeField, Tooltip("고르지 않은 탭")] private Sprite cardOff;
        [SerializeField] private Color textOff = Color.gray;
        [SerializeField] private float offScale = 0.86f;

        private SettingsScreen screen;
        private int index;

        public void Bind(SettingsScreen owner, int tabIndex)
        {
            screen = owner;
            index = tabIndex;
        }

        public void SetSelected(bool value, SettingsTheme theme)
        {
            card.sprite = value ? theme.card : cardOff;
            label.color = value ? theme.cardText : textOff;
            transform.localScale = Vector3.one * (value ? 1f : offScale);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) screen.ShowTab(index);
        }
    }
}
