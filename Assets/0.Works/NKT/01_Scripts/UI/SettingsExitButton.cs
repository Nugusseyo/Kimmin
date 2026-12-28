using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>세팅 화면의 타이틀로 나가기. 잘못 눌러 하던 판을 잃지 않게 두 번 눌러야 나간다.</summary>
    public class SettingsExitButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private SettingsScreen screen;
        [SerializeField] private Image card;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Sprite cardOff;
        [SerializeField] private Color textOff = Color.white;
        [SerializeField] private string message = "타이틀로 나가기";
        [SerializeField, Tooltip("한 번 누른 뒤에 바뀌는 글자")] private string confirmMessage = "정말 나가기?";

        private bool lit, armed;

        private void OnEnable() => Show(false, false);

        /// <summary>탭이 바뀌어 색이 달라졌을 때 부른다.</summary>
        public void Refresh() => Show(lit, armed);

        public void OnPointerEnter(PointerEventData e) => Show(true, false);

        public void OnPointerExit(PointerEventData e) => Show(false, false);

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            if (armed)
            {
                screen.ExitToTitle();
                return;
            }
            Show(true, true);
            transform.DOKill(true);
            transform.DOPunchScale(Vector3.one * 0.1f, 0.2f, 8, 0.6f).SetUpdate(true).SetLink(gameObject);
        }

        private void Show(bool pointed, bool confirming)
        {
            lit = pointed;
            armed = confirming;
            card.sprite = lit ? screen.Theme.card : cardOff;
            label.color = lit ? screen.Theme.cardText : textOff;
            label.text = confirming ? confirmMessage : message;
        }
    }
}
