using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJM.UI
{
    [DisallowMultipleComponent]
    public sealed class UiHoverRelay : MonoBehaviour, IPointerEnterHandler
    {
        [SerializeField, HideInInspector] Behaviour control;

        public static void Attach(Behaviour control)
        {
            if (control.GetComponentInParent<JJM.Shop.ShopView>(true)) return;
            if (!control.TryGetComponent<UiHoverRelay>(out var relay))
                relay = control.gameObject.AddComponent<UiHoverRelay>();
            relay.control = control;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!control || !control.isActiveAndEnabled || !e.IsPointerMoving() || e.dragging) return;
            // The gear, exit and ranking controls animate on every pointer entry.
            if (control is Button button && !ChangesAppearance(button, e)) return;
            UiClickSound.Hover();
        }

        static bool ChangesAppearance(Button button, PointerEventData e)
        {
            if (!button.IsInteractable() || e.selectedObject == button.gameObject ||
                e.pointerPress == button.gameObject) return false;

            var graphic = button.targetGraphic;
            if (!graphic || !graphic.isActiveAndEnabled || graphic.color.a <= 0 ||
                graphic.canvasRenderer.GetInheritedAlpha() <= 0) return false;

            if (button.transition == Selectable.Transition.ColorTint)
            {
                var colors = button.colors;
                Color normal = graphic.color * colors.normalColor * colors.colorMultiplier;
                Color highlighted = graphic.color * colors.highlightedColor * colors.colorMultiplier;
                return normal != highlighted && (normal.a > 0 || highlighted.a > 0);
            }

            if (button.transition == Selectable.Transition.SpriteSwap && graphic is Image image)
            {
                var sprite = button.spriteState.highlightedSprite;
                return sprite && sprite != image.sprite;
            }
            return false;
        }
    }
}
