using DG.Tweening;
using JCJ.Ranking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>랭킹 한 줄. 내 줄에는 흰 바탕이 깔린다.</summary>
    public sealed class RankingRow : MonoBehaviour
    {
        [SerializeField] private RectTransform body;
        [SerializeField, Tooltip("내 줄에만 깔리는 흰 바탕")] private GameObject paper;
        [SerializeField] private Image medal;
        [SerializeField, Tooltip("1위부터 순서대로. 나머지 순위는 숫자만 나온다")] private Sprite[] medals;
        [SerializeField] private TMP_Text rankText;
        [SerializeField, Tooltip("고른 색으로 물드는 발바닥")] private Image paw;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private Color normal = Color.white;
        [SerializeField, Tooltip("메달과 흰 바탕 위에 올라간 글자색")] private Color onPaper = Color.black;

        private bool isMine;

        public void Show(in RankingEntry entry, string score, Color color, float delay)
        {
            gameObject.SetActive(true);
            var hasMedal = entry.Rank <= medals.Length;
            isMine = entry.IsMine;
            paper.SetActive(isMine);
            medal.enabled = hasMedal;
            if (hasMedal) medal.sprite = medals[entry.Rank - 1];
            rankText.text = entry.Rank.ToString();
            rankText.color = hasMedal || isMine ? onPaper : normal;
            Paint(entry.Player.Name, color);
            scoreText.text = score;
            scoreText.color = isMine ? onPaper : normal;

            body.DOKill();
            body.anchoredPosition = Vector2.zero;
            body.DOAnchorPosX(-1400f, 0.3f).From().SetDelay(delay).SetEase(Ease.OutBack, 0.8f).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>이름과 색만 바로 바꾼다. 흰 바탕에서는 밝은 이름이 안 보이므로 발바닥만 물들인다.</summary>
        public void Paint(string playerName, Color color)
        {
            nameText.text = playerName;
            nameText.color = isMine ? onPaper : color;
            paw.color = color;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
