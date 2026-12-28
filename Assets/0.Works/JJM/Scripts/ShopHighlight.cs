using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJM.Shop
{
    public sealed class ShopHighlight : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public ShopInk meter;
        public ShopHighlight[] siblings;
        public void OnPointerEnter(PointerEventData e) => SelectRow();
        public void OnSelect(BaseEventData e) => SelectRow();
        public void SelectRow()
        {
            foreach(var item in siblings) item.Paint(item == this);
        }
        void Paint(bool selected)
        {
            var row = GetComponent<UpgradeRow>();
            var ink = selected ? new Color32(21,17,26,255) : new Color32(250,249,245,255);
            row.title.color = row.stats.color = row.level.color = ink;
            GetComponent<Image>().color = selected ? new Color32(250,249,245,255) : new Color32(0,0,0,0);
        }
    }
}
