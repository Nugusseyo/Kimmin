using System;
using Kimmin.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>랭킹 화면의 탭. 설정 화면의 탭과 같은 모양이다.</summary>
    public sealed class RankingTab : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private Image card;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Sprite cardOff;
        [SerializeField] private Color textOff = Color.gray;
        [SerializeField] private float offScale = 0.86f;

        private Action chosen;

        public void Bind(Action onChoose) => chosen = onChoose;

        public void SetSelected(bool selected, SettingsTheme theme)
        {
            card.sprite = selected ? theme.card : cardOff;
            label.color = selected ? theme.cardText : textOff;
            transform.localScale = Vector3.one * (selected ? 1f : offScale);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) chosen?.Invoke();
        }
    }
}
