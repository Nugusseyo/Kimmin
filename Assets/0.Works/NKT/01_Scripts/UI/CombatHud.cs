using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>
    /// 전투 HUD 표시 담당. 게임 로직은 없고, 값이 바뀔 때 바깥에서 Set 함수를 부른다.
    /// </summary>
    public class CombatHud : MonoBehaviour
    {
        [Serializable]
        public class WeaponStyle
        {
            public string displayName;
            public Sprite pipFull;
            public Sprite pipEmpty;
            public Sprite crosshair;
        }

        [Header("플레이어")]
        [SerializeField] private Image hpFill;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private RectTransform portrait;
        [SerializeField] private Sprite hpNormal;
        [SerializeField] private Sprite hpLow;
        [SerializeField, Range(0f, 1f)] private float hpLowRatio = 0.3f;

        [Header("바리케이드")]
        [SerializeField] private RectTransform boxRow;
        [SerializeField] private Image[] boxes;
        [SerializeField] private Sprite boxFull;
        [SerializeField] private Sprite boxBroken;
        [SerializeField] private Sprite boxEmpty;

        [Header("웨이브")]
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private Image[] paws;
        [SerializeField] private Sprite pawOn;
        [SerializeField] private Sprite pawOff;
        [SerializeField] private RectTransform bossHead;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private Color timeNormal = Color.white;
        [SerializeField] private Color timeUrgent = Color.red;
        [SerializeField, Min(0)] private int urgentSeconds = 10;

        [Header("재화")]
        [SerializeField] private RectTransform goldIcon;
        [SerializeField] private TMP_Text goldText;

        [Header("무기")]
        [SerializeField] private WeaponStyle[] weapons;
        [SerializeField, Tooltip("말의 순서가 weapons 순서와 같아야 한다")] private WeaponWheel wheel;
        [SerializeField] private TMP_Text weaponName;
        [SerializeField] private TMP_Text magazineText;
        [SerializeField, Tooltip("바꿔 들 무기에 남은 탄약")] private TMP_Text offhandText;
        [SerializeField] private Image crosshair;

        [Header("탄약 조각 (조준점 둘레)")]
        [SerializeField] private Image[] pips;
        [SerializeField] private float pipRadius = 104f;
        [SerializeField, Tooltip("부채꼴 전체 각도")] private float pipArc = 150f;
        [SerializeField, Tooltip("부채꼴 가운데 방향. 0이 위, 180이 아래")] private float pipDirection = 180f;

        private int selected = -1;
        private int shownSeconds = -1;
        private int shownPips = -1;
        private int shownPaws = -1;

        public int WeaponCount => weapons.Length;

        public void SetHealth(float current, float max)
        {
            float ratio = Ratio(current, max);
            bool hurt = ratio < hpFill.fillAmount - 0.001f;
            hpFill.fillAmount = ratio;
            hpFill.sprite = ratio <= hpLowRatio ? hpLow : hpNormal;
            hpText.SetText("{0}", Mathf.CeilToInt(Mathf.Max(0f, current)));
            if (hurt && !DOTween.IsTweening(portrait)) Punch(portrait, 0.14f); // 지속 피해에도 연출이 끊기지 않게
        }

        /// <summary>바리케이드 체력을 택배 상자로 표시한다. 반쯤 닳은 칸은 부서진 상자가 된다.</summary>
        public void SetBaseHealth(float current, float max)
        {
            float amount = Ratio(current, max) * boxes.Length;
            int full = Mathf.FloorToInt(amount + 0.0001f);
            bool partial = amount - full > 0.0001f;
            for (int i = 0; i < boxes.Length; i++)
            {
                Sprite next = i < full ? boxFull : i == full && partial ? boxBroken : boxEmpty;
                if (boxes[i].sprite == next) continue;
                boxes[i].sprite = next;
                if (next != boxFull) Punch(boxRow, 0.1f);
            }
        }

        public void SetWave(int wave)
        {
            waveText.SetText("{0}", wave);
            Punch(waveText.rectTransform, 0.2f);
        }

        /// <summary>보스까지 온 정도(0~1)를 발자국으로 표시한다.</summary>
        public void SetBossProgress(float ratio)
        {
            int count = Mathf.FloorToInt(Mathf.Clamp01(ratio) * paws.Length + 0.0001f);
            if (count == shownPaws) return;
            shownPaws = count;
            for (int i = 0; i < paws.Length; i++) paws[i].sprite = i < count ? pawOn : pawOff;
            if (count == paws.Length) Punch(bossHead, 0.3f);
        }

        /// <summary>매 프레임 불러도 된다. 초가 바뀔 때만 글자를 다시 그린다.</summary>
        public void SetTimeLeft(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            if (total == shownSeconds) return;
            shownSeconds = total;
            timeText.SetText("{0}:{1:00}", (float)(total / 60), (float)(total % 60));
            bool urgent = total <= urgentSeconds;
            timeText.color = urgent ? timeUrgent : timeNormal;
            if (urgent && total > 0) Punch(timeText.rectTransform, 0.18f);
        }

        public void SetGold(int amount)
        {
            goldText.text = amount.ToString("N0");
            Punch(goldIcon, 0.16f);
        }

        /// <summary>
        /// 무기 순서를 보여준다. [0] 든 무기, [1] 바꿔 들 무기, [2]부터 대기 순서. 순서가 바뀌면 판이 돈다.
        /// 이어서 SetAmmo를 불러야 탄약이 맞는다.
        /// </summary>
        public void SetWeapons(IReadOnlyList<int> order)
        {
            if (!wheel.Show(order)) return;
            if (order[0] == selected) return;
            selected = order[0];
            WeaponStyle style = weapons[selected];
            crosshair.sprite = style.crosshair;
            weaponName.text = style.displayName;
            shownPips = -1;
        }

        /// <param name="ammo">든 무기에 남은 탄약</param>
        /// <param name="ammoMax">든 무기의 최대 탄약</param>
        /// <param name="offhandAmmo">바꿔 들 무기에 남은 탄약</param>
        public void SetAmmo(int ammo, int ammoMax, int offhandAmmo)
        {
            magazineText.SetText("{0}", ammo);
            offhandText.SetText("{0}", offhandAmmo);
            if (selected < 0) return;

            int count = Mathf.Clamp(ammoMax, 0, pips.Length);
            if (count != shownPips) LayoutPips(count);

            // 탄약이 조각 수보다 크면 비율로 나눠 표시한다
            int full = Mathf.Clamp(Mathf.CeilToInt(Ratio(ammo, ammoMax) * count), 0, count);
            WeaponStyle style = weapons[selected];
            for (int i = 0; i < count; i++)
                pips[i].sprite = i < full ? style.pipFull : style.pipEmpty;
        }

        /// <summary>발사 순간에 부른다. 조준점이 벌어지고 무기 얼굴이 움찔한다.</summary>
        public void PlayFire()
        {
            Punch(crosshair.rectTransform, 0.22f);
            if (selected >= 0) Punch(wheel.HeadOf(selected), 0.08f);
        }

        private static float Ratio(float current, float max) => max > 0f ? Mathf.Clamp01(current / max) : 0f;

        private void LayoutPips(int count)
        {
            shownPips = count;
            for (int i = 0; i < pips.Length; i++)
            {
                bool used = i < count;
                pips[i].gameObject.SetActive(used);
                if (!used) continue;
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                float angle = pipDirection + Mathf.Lerp(-pipArc * 0.5f, pipArc * 0.5f, t);
                Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
                RectTransform rect = pips[i].rectTransform;
                rect.localRotation = rotation;
                rect.anchoredPosition = rotation * Vector3.up * pipRadius;
            }
        }

        private static void Punch(RectTransform target, float strength)
        {
            if (!Application.isPlaying) return;
            target.DOKill(true);
            target.DOPunchScale(Vector3.one * strength, 0.22f, 8, 0.6f).SetLink(target.gameObject);
        }
    }
}
