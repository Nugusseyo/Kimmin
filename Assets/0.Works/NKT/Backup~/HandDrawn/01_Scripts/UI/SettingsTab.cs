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
        [SerializeField] private Color cardOn = Color.red;
        [SerializeField] private Color cardOff = Color.gray;
        [SerializeField] private Color textOn = Color.white;
        [SerializeField] private Color textOff = Color.gray;
        [SerializeField] private float offScale = 0.86f;

        private SettingsScreen screen;
        private int index;

        public void Bind(SettingsScreen owner, int tabIndex)
        {
            screen = owner;
            index = tabIndex;
        }

        public void SetSelected(bool value)
        {
            card.color = value ? cardOn : cardOff;
            label.color = value ? textOn : textOff;
            transform.localScale = Vector3.one * (value ? 1f : offScale);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) screen.ShowTab(index);
        }
    }
}
