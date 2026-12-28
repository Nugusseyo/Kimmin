using Kimmin.Settings;
using TMPro;
using UnityEngine;

namespace Kimmin.UI
{
    /// <summary>HUD에 지금 물린 무기 교체 키를 적는다.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class KeyLabel : MonoBehaviour
    {
        private TMP_Text text;

        private void OnEnable()
        {
            text = GetComponent<TMP_Text>();
            GameKeys.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => GameKeys.Changed -= Refresh;

        private void Refresh() => text.text = KeyNames.ShortOf(GameKeys.Swap.Path);
    }
}
