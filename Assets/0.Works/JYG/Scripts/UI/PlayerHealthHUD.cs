using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    public class PlayerHealthHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [Tooltip("배경을 부모로 두고, 체력 비율만큼 가로로 늘어나는 이미지")]
        [SerializeField] private RectTransform fill;
        [SerializeField] private Text label;

        private void OnEnable()
        {
            playerHealth.Changed += Refresh;
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            playerHealth.Changed -= Refresh;
        }

        private void Refresh()
        {
            fill.anchorMax = new Vector2(playerHealth.Ratio, 1f);
            label.text = $"체력 {Mathf.CeilToInt(playerHealth.Current)} / {Mathf.CeilToInt(playerHealth.Max)}";
        }
    }
}
