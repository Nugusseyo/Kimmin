using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Kimmin.UI
{
    /// <summary>타이틀과 게임 오버에서 쓰는 메뉴 버튼. 고르면 카드가 깔리고 발바닥이 나온다.</summary>
    public class MenuButton : MonoBehaviour, IPointerMoveHandler, IPointerClickHandler
    {
        [SerializeField, Tooltip("함께 움직이는 부분")] private RectTransform body;
        [SerializeField] private RectTransform card;
        [SerializeField] private RectTransform cursor;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color normal = Color.white;
        [SerializeField, Tooltip("카드 위에 올라간 글자색")] private Color onCard = Color.black;
        [SerializeField, Tooltip("고르면 오른쪽으로 나오는 거리(px)")] private float push = 24f;

        private Action<int> pointed, chosen;
        private int index;
        private bool selected;

        public void Bind(int itemIndex, Action<int> onPoint, Action<int> onChoose)
        {
            index = itemIndex;
            pointed = onPoint;
            chosen = onChoose;
        }

        public void SetSelected(bool value)
        {
            label.color = value ? onCard : normal;
            card.gameObject.SetActive(value);
            cursor.gameObject.SetActive(value);
            if (value == selected) return;
            selected = value;

            body.DOKill();
            body.DOAnchorPosX(value ? push : 0f, 0.16f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(body.gameObject);
            if (!value) return;
            card.DOKill();
            card.localScale = new Vector3(0.7f, 1f, 1f);
            card.DOScaleX(1f, 0.16f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(card.gameObject);
        }

        public void PlayIntro(float delay)
        {
            RectTransform root = (RectTransform)transform;
            root.DOAnchorPosX(-700f, 0.35f).From(true).SetDelay(delay).SetEase(Ease.OutBack, 1.1f).SetUpdate(true).SetLink(gameObject);
        }

        public void PlayChoose()
        {
            label.transform.DOKill(true);
            label.transform.DOPunchScale(Vector3.one * 0.14f, 0.2f, 8, 0.6f).SetUpdate(true).SetLink(label.gameObject);
        }

        public void OnPointerMove(PointerEventData e)
        {
            bool wasSelected = selected;
            pointed?.Invoke(index);
            if (!wasSelected && selected && e.IsPointerMoving()) JJM.UI.UiClickSound.Hover();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) chosen?.Invoke(index);
        }
    }
}
