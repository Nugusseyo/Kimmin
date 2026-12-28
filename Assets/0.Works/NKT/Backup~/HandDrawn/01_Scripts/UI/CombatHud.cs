using System;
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
            public Sprite head;
            public Sprite pipFull;
            public Sprite pipEmpty;
            public Sprite crosshair;
        }

        [Serializable]
        public class WeaponSlot
        {
            public RectTransform root;
            public Image card;
            public Image head;
        }

        [Header("플레이어")]
        [SerializeField] private Image hpFill;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private RectTransform portrait;
        [SerializeField] private Color hpNormal = Color.white;
        [SerializeField] private Color hpLow = Color.red;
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
        [SerializeField] private RectTransform feedIcon;
        [SerializeField] private TMP_Text feedText;

        [Header("무기")]
        [SerializeField] private WeaponStyle[] weapons;
        [SerializeField] private WeaponSlot[] slots;
        [SerializeField] private Color cardNormal = Color.white;
        [SerializeField] private Color cardSelected = Color.red;
        [SerializeField] private Color cardLocked = Color.gray;
        [SerializeField] private Color headLocked = Color.black;
        [SerializeField] private Image currentHead;
        [SerializeField] private TMP_Text weaponName;
        [SerializeField] private TMP_Text magazineText;
        [SerializeField] private TMP_Text reserveText;
        [SerializeField] private Image crosshair;

        [Header("탄약 조각 (조준점 둘레)")]
        [SerializeField] private Image[] pips;
        [SerializeField] private float pipRadius = 104f;
        [SerializeField, Tooltip("부채꼴 전체 각도")] private float pipArc = 150f;
        [SerializeField, Tooltip("부채꼴 가운데 방향. 0이 위, 180이 아래")] private float pipDirection = 180f;

        private bool[] owned;
        private int selected = -1;
        private int shownSeconds = -1;
        private int shownPips = -1;
        private int shownPaws = -1;

        public int WeaponCount => weapons.Length;
        public int SelectedWeapon => selected;

        public bool IsWeaponOwned(int index) => IsWeapon(index) && Owned[index];

        public void SetHealth(float current, float max)
        {
            float ratio = Ratio(current, max);
            bool hurt = ratio < hpFill.fillAmount - 0.001f;
            hpFill.fillAmount = ratio;
            hpFill.color = ratio <= hpLowRatio ? hpLow : hpNormal;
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

        public void SetFeed(int amount)
        {
            feedText.text = amount.ToString("N0");
            Punch(feedIcon, 0.16f);
        }

        public void SetWeaponOwned(int index, bool value)
        {
            if (!IsWeapon(index))
            {
                Debug.LogWarning($"[CombatHud] 없는 무기 번호: {index}", this);
                return;
            }
            if (!value && index == selected)
            {
                Debug.LogWarning("[CombatHud] 들고 있는 무기는 뺄 수 없다. 다른 무기로 바꾼 뒤 부를 것", this);
                return;
            }
            Owned[index] = value;
            RefreshSlot(index);
        }

        /// <summary>갖고 있는 무기로 바꾼다. 이어서 SetAmmo를 불러야 탄약이 맞는다.</summary>
        public bool SelectWeapon(int index)
        {
            if (!IsWeaponOwned(index)) return false;
            int previous = selected;
            selected = index;
            WeaponStyle style = weapons[index];
            currentHead.sprite = style.head;
            crosshair.sprite = style.crosshair;
            weaponName.text = style.displayName;
            shownPips = -1;

            if (previous >= 0) RefreshSlot(previous);
            RefreshSlot(index);
            Punch(currentHead.rectTransform, 0.18f);
            Punch(slots[index].root, 0.2f);
            return true;
        }

        public void SetAmmo(int magazine, int magazineSize, int reserve)
        {
            magazineText.SetText("{0}", magazine);
            reserveText.SetText("예비 {0}", reserve);
            if (selected < 0) return;

            int count = Mathf.Clamp(magazineSize, 0, pips.Length);
            if (count != shownPips) LayoutPips(count);

            // 탄창이 조각 수보다 크면 비율로 나눠 표시한다
            int full = Mathf.Clamp(Mathf.CeilToInt(Ratio(magazine, magazineSize) * count), 0, count);
            WeaponStyle style = weapons[selected];
            for (int i = 0; i < count; i++)
                pips[i].sprite = i < full ? style.pipFull : style.pipEmpty;
        }

        /// <summary>발사 순간에 부른다. 조준점이 벌어지고 무기 얼굴이 움찔한다.</summary>
        public void PlayFire()
        {
            Punch(crosshair.rectTransform, 0.22f);
            Punch(currentHead.rectTransform, 0.08f);
        }

        private bool[] Owned => owned ??= new bool[weapons.Length];

        private bool IsWeapon(int index) => index >= 0 && index < weapons.Length;

        private static float Ratio(float current, float max) => max > 0f ? Mathf.Clamp01(current / max) : 0f;

        private void RefreshSlot(int index)
        {
            WeaponSlot slot = slots[index];
            bool has = Owned[index];
            slot.head.color = has ? Color.white : headLocked; // 못 얻은 무기는 실루엣만 보인다
            slot.card.color = index == selected ? cardSelected : has ? cardNormal : cardLocked;
        }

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
