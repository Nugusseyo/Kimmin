using Kimmin.Settings;
using TMPro;
using UnityEngine;

namespace Kimmin.UI
{
    /// <summary>HUD 무기 칸에 지금 물린 키를 적는다.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class KeyLabel : MonoBehaviour
    {
        [SerializeField, Range(0, 5), Tooltip("0이 무기 1")] private int weapon;

        private TMP_Text text;

        private void OnEnable()
        {
            text = GetComponent<TMP_Text>();
            GameKeys.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => GameKeys.Changed -= Refresh;

        private void Refresh() => text.text = KeyNames.ShortOf(GameKeys.Weapons[weapon].Path);
    }
}
