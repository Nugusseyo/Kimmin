using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>랭킹에 쓸 색을 고르는 칸. 고른 칸은 커지고 발바닥이 찍힌다.</summary>
    public sealed class RankingSwatch : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private Image card;
        [SerializeField] private GameObject mark;

        private Action chosen;

        public void Bind(Color color, Action onChoose)
        {
            card.color = color;
            chosen = onChoose;
        }

        public void SetSelected(bool selected)
        {
            mark.SetActive(selected);
            transform.DOKill();
            transform.DOScale(selected ? 1.25f : 1f, 0.16f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) chosen?.Invoke();
        }
    }
}
