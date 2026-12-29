using System;
using System.Linq;
using JCJ.Integration;
using JJM.Shop;
using JYG.Weapons;
using TMPro;
using UnityEngine;

namespace Kimmin.UI
{
    /// <summary>
    /// 상점의 무기 강화 화면에서 마우스를 올린 곳에 설명을 띄운다.
    /// 왼쪽 무기에는 무기와 궁극기 설명을, 강화 카드에는 그 항목을 끝까지 올렸을 때의 효과를 보여준다.
    /// </summary>
    public sealed class WeaponTooltip : MonoBehaviour
    {
        [Serializable]
        private struct Entry
        {
            [Tooltip("무기를 한 줄로 설명하는 글")]
            public string description;
            public UltimateDataSO ultimate;
        }

        private const int None = -1;

        [SerializeField] private ShopInstaller shop;
        [SerializeField, Tooltip("상점의 무기 번호 순서")] private Entry[] entries;

        [Header("왼쪽 무기")]
        [SerializeField] private RectTransform weaponTip;
        [SerializeField, Tooltip("무기 단추 가운데에서 툴팁까지")] private Vector2 weaponOffset;
        [SerializeField] private TMP_Text weaponName;
        [SerializeField] private TMP_Text weaponText;
        [SerializeField] private TMP_Text ultimateName;
        [SerializeField] private TMP_Text ultimateText;
        [SerializeField] private TMP_Text stageText;

        [Header("강화 카드")]
        [SerializeField] private RectTransform cardTip;
        [SerializeField, Tooltip("카드 가운데에서 툴팁까지")] private Vector2 cardOffset;
        [SerializeField] private TMP_Text cardText;
        [SerializeField, Tooltip("글 위아래로 두는 여백의 합")] private float cardPadding = 44f;

        private WeaponTooltipArea[] weaponAreas;
        private WeaponTooltipArea[] cardAreas;
        private (int weapon, int card, WeaponType selected) shown = (None, None, default);

        // 튜토리얼이 툴팁이 떴는지 보고 그 자리를 밝힌다. 이 컴포넌트를 끄면 떠 있던 툴팁이 그대로 남는다.
        public RectTransform WeaponTip => weaponTip;
        public RectTransform CardTip => cardTip;

        // 씬에서 단추를 더할 수 있어, 자리를 미리 붙여 두지 않고 상점이 쓰는 목록에서 만든다.
        private void Awake()
        {
            weaponAreas = shop.view.Tabs.Select(AddArea).ToArray();
            cardAreas = shop.view.rows.Select(AddArea).ToArray();
        }

        private static WeaponTooltipArea AddArea(Component target) => target.gameObject.AddComponent<WeaponTooltipArea>();

        private void OnEnable()
        {
            shown = (None, None, default);
            weaponTip.gameObject.SetActive(false);
            cardTip.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            var isWeaponPage = shop.view.Page == ShopPage.Weapon;
            var target = (
                weapon: isWeaponPage ? FindHovered(weaponAreas) : None,
                card: isWeaponPage ? FindHovered(cardAreas) : None,
                selected: shop.view.Weapon);
            if (target == shown) return;

            shown = target;
            weaponTip.gameObject.SetActive(target.weapon != None);
            cardTip.gameObject.SetActive(target.card != None);
            if (target.weapon != None) ShowWeapon(target.weapon);
            if (target.card != None) ShowCard(target.card, target.selected);
        }

        private static int FindHovered(WeaponTooltipArea[] areas) => Array.FindIndex(areas, area => area.IsHovered);

        private void ShowWeapon(int index)
        {
            var entry = entries[index];
            weaponName.text = shop.Profile((WeaponType)index).displayName;
            weaponText.text = entry.description;
            ultimateName.text = $"궁극기: {entry.ultimate.DisplayName}";
            ultimateText.text = WeaponTooltipText.Summary(entry.ultimate);
            stageText.text = $"강화 {WeaponUpgrades.LevelsPerStage}번마다 {WeaponTooltipText.Stage(entry.ultimate)}";
            weaponTip.anchoredPosition = PositionOf(weaponAreas[index]) + weaponOffset;
        }

        private void ShowCard(int index, WeaponType weapon)
        {
            var stat = shop.Profile(weapon).rules[index].stat;
            if (!WeaponUpgrades.TryGetPerk(weapon, stat, out var perk))
            {
                cardTip.gameObject.SetActive(false);
                return;
            }

            cardText.text = $"<size=113%>최대 강화시:</size>\n{WeaponTooltipText.Perk(perk, entries[(int)weapon].ultimate)}";
            var height = cardText.GetPreferredValues(cardText.text, cardText.rectTransform.rect.width, 0f).y;
            cardTip.sizeDelta = new Vector2(cardTip.sizeDelta.x, height + cardPadding);
            cardTip.anchoredPosition = PositionOf(cardAreas[index]) + cardOffset;
        }

        private static Vector2 PositionOf(WeaponTooltipArea area) => ((RectTransform)area.transform).anchoredPosition;
    }
}
