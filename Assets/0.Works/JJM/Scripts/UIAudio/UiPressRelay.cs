using Kimmin.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JJM.UI
{
    [DisallowMultipleComponent]
    public sealed class UiPressRelay : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            // Volume controls already play a sample, and sliders should not tick during drag.
            if (TryGetComponent<SettingsRow>(out var row) && row.Option?.Kind == SettingsOptionKind.Gauge) return;
            UiClickSound.Click();
        }
    }
}
