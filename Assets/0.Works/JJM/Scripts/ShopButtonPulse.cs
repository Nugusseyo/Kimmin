using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJM.Shop
{
    public sealed class ShopButtonPulse : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Range(1f, 1.2f)] public float peak = 1.075f;
        [Range(.08f, .4f)] public float duration = .18f;
        [Range(.8f,1f)] public float pressedScale = .925f;
        public GameObject closeTarget;
        Vector3 rest;
        float elapsed;
        float start;
        bool running, held, closing;

        void OnEnable() => rest = transform.localScale;

        public void OnPointerDown(PointerEventData e)
        {
            if (closing || e.button != PointerEventData.InputButton.Left || !GetComponent<Button>().IsInteractable()) return;
            held = true;
            running = false;
            Scale(pressedScale);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!held || e.button != PointerEventData.InputButton.Left) return;
            held = false;
            Scale(1);
        }

        public void Play()
        {
            if (closing) return;
            held = false;
            closing = closeTarget != null;
            running = true;
            elapsed = 0;
            start = pressedScale;
            Scale(start);
        }

        void Update()
        {
            if (running) Advance(Time.unscaledDeltaTime);
        }

        void Advance(float dt)
        {
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, duration));
            float dip = 1 - (peak - 1) * .28f;
            float value = t < .35f ? Mathf.SmoothStep(start, peak, t / .35f)
                : t < .7f ? Mathf.SmoothStep(peak, dip, (t - .35f) / .35f)
                : Mathf.SmoothStep(dip, 1, (t - .7f) / .3f);
            Scale(value);
            if (t < 1) return;
            running = false;
            if (closing && closeTarget) closeTarget.SetActive(false);
            closing = false;
        }

        void Scale(float factor)
        {
            transform.localScale = Vector3.Scale(rest, new Vector3(1 + (factor-1)*.74f, factor, 1));
        }

        void OnDisable()
        {
            transform.localScale = rest;
            held = running = closing = false;
        }
    }
}
