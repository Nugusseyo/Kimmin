using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Kimmin.UI
{
    /// <summary>
    /// 세팅 화면을 여는 톱니. uGUI Button은 한 번 누르면 선택된 채로 남아 스페이스나 엔터에도 눌리므로 쓰지 않는다.
    /// </summary>
    public class SettingsOpenButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private SettingsScreen screen;
        [SerializeField] private RectTransform icon;
        [SerializeField, Tooltip("가리켰을 때 도는 각도")] private float turn = -45f;

        public void OnPointerEnter(PointerEventData e) => Turn(turn, 1.12f);

        public void OnPointerExit(PointerEventData e) => Turn(0f, 1f);

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) screen.Open();
        }

        private void Turn(float angle, float scale)
        {
            icon.DOKill();
            icon.DOLocalRotate(new Vector3(0f, 0f, angle), 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(icon.gameObject);
            icon.DOScale(scale, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(icon.gameObject);
        }
    }
}
