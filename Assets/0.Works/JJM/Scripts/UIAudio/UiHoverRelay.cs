using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJM.UI
{
    [DisallowMultipleComponent]
    public sealed class UiHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
    {
        bool played;

        public static void Attach(Component control)
        {
            if (!control.TryGetComponent<UiHoverRelay>(out _))
                control.gameObject.AddComponent<UiHoverRelay>();
        }

        public void OnPointerEnter(PointerEventData e) => OnPointerMove(e);
        public void OnPointerMove(PointerEventData e)
        {
            if (played || !e.IsPointerMoving() || e.dragging) return;
            played = true;
            if (TryGetComponent<Selectable>(out var button) &&
                (!button.isActiveAndEnabled || !button.IsInteractable())) return;
            UiClickSound.Hover();
        }

        public void OnPointerExit(PointerEventData e) => played = false;
        void OnDisable() => played = false;
    }
}
