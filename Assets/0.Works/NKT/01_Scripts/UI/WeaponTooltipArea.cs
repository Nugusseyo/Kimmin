using UnityEngine;
using UnityEngine.EventSystems;

namespace Kimmin.UI
{
    /// <summary>마우스를 올리면 툴팁이 뜨는 자리. 무엇을 띄울지는 <see cref="WeaponTooltip"/>이 정한다.</summary>
    public sealed class WeaponTooltipArea : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal bool IsHovered { get; private set; }

        public void OnPointerEnter(PointerEventData eventData) => IsHovered = true;
        public void OnPointerExit(PointerEventData eventData) => IsHovered = false;

        // 올려 둔 채로 꺼지면 나갔다는 신호가 오지 않는다.
        private void OnDisable() => IsHovered = false;
    }
}
