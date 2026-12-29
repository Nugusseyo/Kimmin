using DG.Tweening;
using TMPro;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>웨이브를 비웠을 때 웨이브 표시 아래에 잠깐 뜨는 작은 판. 발바닥 도장이 찍히고 위로 사라진다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class WaveClearNotice : MonoBehaviour
    {
        private const float StampDelay = 0.12f;
        private const float StampTime = 0.16f;

        [SerializeField] private CanvasGroup group;
        [Tooltip("판과 글자를 담은 묶음. 이 묶음만 움직인다")]
        [SerializeField] private RectTransform body;
        [SerializeField] private RectTransform stamp;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color clearColor = new Color(1f, 0.77f, 0.17f);
        [Tooltip("다 나온 뒤 머무는 시간(초)")]
        [SerializeField, Min(0)] private float hold = 1.1f;
        [SerializeField, Min(0.01f)] private float openTime = 0.2f;
        [SerializeField, Min(0.01f)] private float closeTime = 0.22f;
        [Tooltip("나오고 들어갈 때 움직이는 거리(1080p 기준 픽셀)")]
        [SerializeField, Min(0)] private float slide = 22f;

        private Sequence motion;

        public void Show(int wave)
        {
            motion?.Kill();
            label.text = $"웨이브 {wave} <color=#{ColorUtility.ToHtmlStringRGB(clearColor)}>클리어!</color>";
            gameObject.SetActive(true);
            group.alpha = 0f;
            body.anchoredPosition = new Vector2(0f, slide);
            body.localScale = Vector3.one;
            stamp.localScale = Vector3.zero;

            // 뜨자마자 상점을 열어도 멈춘 채 남지 않게 멈추지 않는 시간을 쓴다.
            motion = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            motion.Append(group.DOFade(1f, openTime));
            motion.Join(body.DOAnchorPosY(0f, openTime).SetEase(Ease.OutCubic));
            motion.Insert(StampDelay, stamp.DOScale(1f, StampTime).From(1.9f, false).SetEase(Ease.InCubic));
            motion.Insert(StampDelay + StampTime, body.DOPunchScale(Vector3.one * 0.06f, 0.22f, 6, 0.6f));
            motion.AppendInterval(hold);
            motion.Append(group.DOFade(0f, closeTime));
            motion.Join(body.DOAnchorPosY(slide, closeTime).SetEase(Ease.InCubic));
            motion.OnComplete(() => gameObject.SetActive(false));
        }

        private void OnDisable()
        {
            motion?.Kill();
            motion = null;
        }
    }
}
