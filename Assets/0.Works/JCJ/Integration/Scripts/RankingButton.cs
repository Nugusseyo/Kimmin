using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>
    /// 랭킹 화면을 여는 버튼. 캔버스 어디에나 프리팹을 놓으면 되고, 화면은 처음 누를 때 만든다.
    /// uGUI Button은 한 번 누르면 선택된 채로 남아 스페이스나 엔터에도 눌리므로 쓰지 않는다.
    /// </summary>
    public sealed class RankingButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private RankingScreen screenPrefab;
        [SerializeField, Tooltip("랭킹이 열린 동안 키 입력을 멈출 화면. TitleScreen이나 GameOverScreen을 넣는다")]
        private Behaviour host;

        [SerializeField] private Image card;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Sprite cardOn;
        [SerializeField] private Sprite cardOff;
        [SerializeField] private Color textOn = Color.black;
        [SerializeField] private Color textOff = Color.white;

        private RankingScreen screen;

        private void OnEnable() => Light(false);

        public void OnPointerEnter(PointerEventData e) => Light(true);

        public void OnPointerExit(PointerEventData e) => Light(false);

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            if (!screen) screen = Instantiate(screenPrefab);
            screen.Open(host);
        }

        private void Light(bool on)
        {
            card.sprite = on ? cardOn : cardOff;
            label.color = on ? textOn : textOff;
            transform.localScale = Vector3.one * (on ? 1.06f : 1f);
        }
    }
}
