using DG.Tweening;
using Kimmin.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>키 설정 한 칸. 이름과 지금 물린 키를 보여준다.</summary>
    public class SettingsKeyCell : MonoBehaviour, IPointerMoveHandler, IPointerDownHandler
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image cap;
        [SerializeField] private TMP_Text capText;
        [SerializeField] private Color ink = Color.black;

        private SettingsScreen screen;
        private int index;

        public GameKey Key { get; private set; }

        public void Bind(SettingsScreen owner, int cellIndex, GameKey key)
        {
            screen = owner;
            index = cellIndex;
            Key = key;
            label.text = key.Label;
        }

        public void Refresh(bool focused, SettingsTheme theme)
        {
            capText.text = KeyNames.Of(Key.Path);
            capText.color = focused ? theme.cardText : ink;
            cap.color = focused ? theme.accent : Color.white;
        }

        public void PlayChange()
        {
            cap.rectTransform.DOKill(true);
            cap.rectTransform.DOPunchScale(Vector3.one * 0.18f, 0.2f, 8, 0.6f).SetUpdate(true).SetLink(cap.gameObject);
        }

        public void OnPointerMove(PointerEventData e)
        {
            if (e.dragging) return;
            var before = cap.color;
            var textBefore = capText.color;
            screen.FocusKey(index);
            if (e.IsPointerMoving() && (cap.color != before || capText.color != textBefore))
                JJM.UI.UiClickSound.Hover();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            screen.FocusKey(index);
            screen.ListenKey();
        }
    }
}
