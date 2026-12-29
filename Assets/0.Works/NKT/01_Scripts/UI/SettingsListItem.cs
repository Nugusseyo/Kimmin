using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>펼친 목록의 한 칸.</summary>
    public class SettingsListItem : MonoBehaviour, IPointerMoveHandler, IPointerClickHandler
    {
        [SerializeField] private Image card;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color paper = Color.white;
        [SerializeField] private Color ink = Color.black;

        private SettingsList list;
        private int index;

        public void Bind(SettingsList owner, int itemIndex, string text)
        {
            list = owner;
            index = itemIndex;
            label.text = text;
        }

        /// <param name="current">지금 쓰는 값</param>
        /// <param name="focused">가리키고 있는 칸</param>
        /// <param name="accent">지금 쓰는 값의 바탕색</param>
        public void SetState(bool current, bool focused, Color accent)
        {
            card.color = focused ? paper : current ? accent : Color.clear;
            label.color = focused || current ? ink : paper;
        }

        public void OnPointerMove(PointerEventData e)
        {
            var before = card.color;
            var textBefore = label.color;
            list.Focus(index);
            if (!e.dragging && e.IsPointerMoving() && (card.color != before || label.color != textBefore))
                JJM.UI.UiClickSound.Hover();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) list.Choose(index);
        }
    }
}
