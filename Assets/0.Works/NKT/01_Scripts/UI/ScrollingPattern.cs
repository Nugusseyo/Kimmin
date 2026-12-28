using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>타일 무늬가 한 방향으로 끝없이 흘러가는 배경. 게임이 멈춰 있어도 움직인다.</summary>
    [RequireComponent(typeof(RawImage))]
    public class ScrollingPattern : MonoBehaviour
    {
        [SerializeField, Tooltip("흐르는 속도(px/초)")] private Vector2 speed = new(40f, 40f);
        [SerializeField, Min(1f), Tooltip("무늬 한 장의 크기(px)")] private float tileSize = 512f;

        private RawImage image;
        private RectTransform rect;
        private Vector2 offset;

        private void Awake()
        {
            image = GetComponent<RawImage>();
            rect = (RectTransform)transform;
        }

        private void Update()
        {
            offset -= speed * (Time.unscaledDeltaTime / tileSize);
            // 오래 켜 두어도 값이 커져 떨리지 않게 한 장 안에서만 돈다
            offset.x = Mathf.Repeat(offset.x, 1f);
            offset.y = Mathf.Repeat(offset.y, 1f);
            image.uvRect = new Rect(offset, rect.rect.size / tileSize);
        }
    }
}
