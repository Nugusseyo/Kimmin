using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace JYG.Items
{
    /// <summary>
    /// 아이템 하나를 썼다는 알림. 화면 오른쪽 밖에서 밀려 들어왔다가 잠시 뒤 다시 나간다.
    /// 나가기 전에 같은 아이템을 또 쓰면 횟수를 늘리고 처음부터 다시 머문다.
    /// </summary>
    public class ItemUseNotice : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text label;
        [Tooltip("글자를 뺀 판의 너비. 판은 여기에 글자 너비를 더한 만큼 길어진다")]
        [SerializeField, Min(0f)] private float extraWidth = 160f;

        [Header("움직임")]
        [Tooltip("다 들어와서 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float stayTime = 1.8f;
        [SerializeField, Min(0f)] private float enterTime = 0.28f;
        [SerializeField, Min(0f)] private float leaveTime = 0.2f;
        [Tooltip("화면 밖으로 나갔을 때 판의 왼쪽 끝이 있을 곳. 화면 가장자리의 여백보다 커야 한다")]
        [SerializeField, Min(0f)] private float outsideMargin = 120f;

        private int _count;
        private Sequence _sequence;

        /// <summary>화면 밖으로 다 나간 순간 발생한다.</summary>
        public event Action<ItemUseNotice> Closed;

        public ItemDataSO Item { get; private set; }

        private RectTransform Rect => (RectTransform)transform;

        /// <summary>알림을 처음 띄운다.</summary>
        /// <param name="top">알림들 가운데 이 알림이 놓일 높이</param>
        public void Open(ItemDataSO item, float top)
        {
            Item = item;
            icon.sprite = item.Icon;
            AddUse();
            Rect.anchoredPosition = new Vector2(GetOutside(), top);
        }

        /// <summary>쓴 횟수를 하나 늘리고 다시 들어와 머문다.</summary>
        public void AddUse()
        {
            _count++;
            label.text = _count > 1 ? $"{Item.DisplayName} 사용 x{_count}" : $"{Item.DisplayName} 사용";
            Rect.sizeDelta = new Vector2(label.preferredWidth + extraWidth, Rect.sizeDelta.y);

            _sequence?.Kill();
            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Append(Rect.DOAnchorPosX(0f, enterTime).SetEase(Ease.OutBack, 1f))
                .Join(icon.transform.DOScale(1f, enterTime * 1.4f).From(0.3f).SetEase(Ease.OutBack, 3f))
                .AppendInterval(stayTime)
                .Append(Rect.DOAnchorPosX(GetOutside(), leaveTime).SetEase(Ease.InBack, 1f))
                .OnComplete(() => Closed?.Invoke(this));
        }

        /// <summary>위의 알림이 사라져 생긴 자리로 올라간다.</summary>
        public void MoveTo(float top)
        {
            Rect.DOAnchorPosY(top, 0.15f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        private float GetOutside() => Rect.sizeDelta.x + outsideMargin;
    }
}
