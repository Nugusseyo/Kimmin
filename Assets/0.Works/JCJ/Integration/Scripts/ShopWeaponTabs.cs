using JJM.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>상점 팝업 왼쪽에 붙어 강화할 무기를 고르는 단추. 단추 순서가 무기 번호다.</summary>
    public sealed class ShopWeaponTabs : MonoBehaviour
    {
        [SerializeField] private ShopView view;
        [SerializeField] private Button[] tabs;
        [SerializeField] private Color selectedColor = new Color(1f, 0.78f, 0.2f);
        [SerializeField] private Color normalColor = new Color(1f, 0.95f, 0.85f);

        private void Awake()
        {
            for (var i = 0; i < tabs.Length; i++)
            {
                var weapon = (WeaponType)i;
                tabs[i].onClick.AddListener(() => Select(weapon));
            }
        }

        // 상점 팝업은 기준 해상도가 달라 화면비에 따라 크기가 따로 변한다. 배율을 맞춰야 늘 팝업 옆에 붙어 있다.
        private void LateUpdate()
        {
            var scale = view.transform.lossyScale.x / transform.parent.lossyScale.x;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>강화할 무기를 고른다. 단추 묶음이 꺼져 있을 때도 부를 수 있다.</summary>
        internal void Select(WeaponType weapon)
        {
            view.Weapon = weapon;
            for (var i = 0; i < tabs.Length; i++)
            {
                var isSelected = i == (int)weapon;
                tabs[i].targetGraphic.color = isSelected ? selectedColor : normalColor;
                tabs[i].transform.localScale = Vector3.one * (isSelected ? 1.12f : 1f);
            }
        }
    }
}
