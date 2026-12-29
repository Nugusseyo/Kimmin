using UnityEngine;
using UnityEngine.EventSystems;

namespace JJM.UI
{
    [DisallowMultipleComponent]
    public sealed class UiClickRelay : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) UiClickSound.Click();
        }
    }
}
