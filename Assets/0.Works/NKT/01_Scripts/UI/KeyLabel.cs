using Kimmin.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>HUD에 지금 물린 키를 적는다. 설정 화면에서 키를 바꾸면 따라 바뀐다.</summary>
    [RequireComponent(typeof(Graphic))]
    public class KeyLabel : MonoBehaviour
    {
        private enum Control { Swap, Cover, Shop, Item1, Item2, Item3, Item4 }

        [SerializeField, Tooltip("어느 조작의 키를 적을지")] private Control control;

        private GameKey Key => control switch
        {
            Control.Swap => GameKeys.Swap,
            Control.Cover => GameKeys.Cover,
            Control.Shop => GameKeys.Shop,
            _ => GameKeys.Items[control - Control.Item1],
        };

        private void OnEnable()
        {
            GameKeys.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => GameKeys.Changed -= Refresh;

        private void Refresh()
        {
            string shown = KeyNames.ShortOf(Key.Path);
            if (TryGetComponent(out TMP_Text label)) label.text = shown;
            else if (TryGetComponent(out Text plain)) plain.text = shown;
        }
    }
}
