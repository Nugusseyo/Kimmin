using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace JYG.Items
{
    /// <summary>아이템 칸 하나. 손에 들면 노랗게 솟아오르고, 쓰지 못하면 좌우로 흔들린다.</summary>
    public class ItemSlotView : MonoBehaviour
    {
        [Tooltip("손에 들었을 때 솟아오르는 부분. 칸의 그림을 모두 자식으로 둔다")]
        [SerializeField] private RectTransform content;
        [SerializeField] private Image tile;
        [SerializeField] private Image icon;
        [SerializeField] private Text count;

        [Header("판")]
        [SerializeField] private Sprite emptyTile;
        [SerializeField] private Sprite filledTile;
        [SerializeField] private Color heldColor = new(1f, 0.8f, 0.2f);

        [Header("움직임")]
        [Tooltip("손에 들었을 때 솟아오르는 높이")]
        [SerializeField, Min(0f)] private float heldHeight = 18f;
        [Tooltip("쓰지 못했을 때 좌우로 흔들리는 폭")]
        [SerializeField, Min(0f)] private float denyShake = 12f;
        [Tooltip("든 것이 바뀌었을 때 아이콘이 커지는 비율")]
        [SerializeField, Min(0f)] private float popScale = 0.3f;

        private ItemSlot _slot;

        public void Show(ItemSlot slot)
        {
            if (slot.Item == _slot.Item && slot.Count == _slot.Count) return;
            _slot = slot;

            tile.sprite = slot.IsEmpty ? emptyTile : filledTile;
            icon.enabled = !slot.IsEmpty;
            icon.sprite = slot.IsEmpty ? null : slot.Item.Icon;
            count.text = slot.Count > 1 ? $"x{slot.Count}" : string.Empty;

            icon.transform.DOKill(true);
            icon.transform.DOPunchScale(Vector3.one * popScale, 0.3f, 5).SetUpdate(true).SetLink(gameObject);
        }

        public void SetHeld(bool isHeld)
        {
            tile.color = isHeld ? heldColor : Color.white;
            content.DOKill();
            content.DOAnchorPosY(isHeld ? heldHeight : 0f, 0.18f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        public void Deny()
        {
            var rect = (RectTransform)transform;
            rect.DOKill(true);
            rect.DOPunchAnchorPos(Vector2.right * denyShake, 0.3f, 14).SetUpdate(true).SetLink(gameObject);
        }
    }
}
