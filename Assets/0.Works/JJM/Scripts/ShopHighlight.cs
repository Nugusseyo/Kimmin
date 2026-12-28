using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJM.Shop
{
    public sealed class ShopHighlight : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public ShopInk meter;
        public ShopHighlight[] siblings;
        [Range(1,1.04f)] public float selectedScale = 1.025f;
        Vector3 rest;
        float scale = 1, from, target = 1, elapsed;
        bool moving;
        void OnEnable() => rest = transform.localScale;
        void OnDisable()
        {
            transform.localScale = rest;
            scale = target = 1;
            moving = false;
        }

        public void OnPointerEnter(PointerEventData e) => SelectRow();
        public void OnSelect(BaseEventData e) => SelectRow();
        public void SelectRow()
        {
            foreach(var item in siblings) item.Paint(item == this);
        }
        void Paint(bool selected)
        {
            var row = GetComponent<UpgradeRow>();
            row.title.color = selected ? new Color32(255,220,103,255) : new Color32(250,249,245,255);
            var art = GetComponentInChildren<ShopComicArt>();
            if (art && art.style == ShopComicArt.Style.Card)
            {
                art.highlighted = selected;
                art.SetVerticesDirty();
            }
            else GetComponent<Image>().color = selected ? new Color32(72,73,80,255) : new Color32(41,42,48,255);
            float next = selected ? selectedScale : 1;
            if (next == target) return;
            from = scale;
            target = next;
            moving = true;
            elapsed = 0;
        }

        void Update()
        {
            if (moving) Advance(Time.unscaledDeltaTime);
        }

        void Advance(float dt)
        {
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / (target > 1 ? .19f : .11f));
            float u = t - 1;
            float ease = target > 1 ? 1 + 3.6f*u*u*u + 2.6f*u*u : 1 + u*u*u;
            scale = Mathf.LerpUnclamped(from,target,ease);
            transform.localScale = new Vector3(rest.x*scale,rest.y*scale,rest.z);
            moving = t < 1;
        }
    }
}

