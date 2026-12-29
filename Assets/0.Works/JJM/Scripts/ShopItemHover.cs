using UnityEngine;
using UnityEngine.EventSystems;

namespace JJM.Shop
{
    public sealed class ShopItemHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public ShopView view;
        public int index;
        public void OnPointerEnter(PointerEventData data) => view.Hover(index, true);
        public void OnPointerExit(PointerEventData data) => view.Hover(index, false);
    }
}
