using DG.Tweening;
using JJM.Shop;
using TMPro;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 골드 표기의 숫자를 맡는다. 처치한 골드는 지갑에 바로 들어가지만, 숫자는 날아온 아이콘이 닿을 때 차오른다.
    /// 쓴 골드는 바로 줄어든다.
    /// </summary>
    public sealed class GoldCounter : MonoBehaviour
    {
        [SerializeField] private ShopInstaller shop;
        [SerializeField] private GoldHud popups;
        [Tooltip("전투 HUD의 골드 숫자")]
        [SerializeField] private TMP_Text amount;
        [Tooltip("전투 HUD의 골드 아이콘. 골드가 여기로 날아온다")]
        [SerializeField] private RectTransform icon;
        [Tooltip("숫자가 차오르는 시간(초)")]
        [SerializeField, Min(0.01f)] private float countTime = 0.35f;
        [SerializeField, Min(0)] private float punch = 0.22f;

        private int from;
        private int target;
        private int shown;
        private float time;

        // 지갑은 상점의 Awake에서 만들어진다.
        private void Start()
        {
            popups.Wallet = icon;
            from = target = Arrived;
            Write(target);
        }

        private void LateUpdate()
        {
            var arrived = Arrived;
            if (arrived != target) Retarget(arrived);
            if (shown == target) return;

            // 상점을 열어 시간이 멈춰도 숫자가 중간에 굳지 않게 한다.
            time += Time.unscaledDeltaTime;
            var left = 1f - Mathf.Clamp01(time / countTime);
            Write(target - Mathf.RoundToInt((target - from) * left * left));
        }

        /// <summary>아직 날아가는 골드를 뺀 잔액.</summary>
        private int Arrived => Mathf.Max(0, shop.Shop.Balance - popups.Flying);

        private void Retarget(int value)
        {
            var gained = value > target;
            target = value;
            from = Mathf.Min(shown, target);
            time = 0f;
            if (from == target) Write(target);
            if (!gained) return;
            icon.DOKill(true);
            icon.DOPunchScale(Vector3.one * punch, 0.2f, 6, 0.6f).SetUpdate(true).SetLink(icon.gameObject);
        }

        private void Write(int value)
        {
            shown = value;
            amount.text = value.ToString("N0");
        }
    }
}
