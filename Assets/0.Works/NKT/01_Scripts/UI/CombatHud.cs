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
        [SerializeField, Tooltip("체력바 위로 떠오르는 대미지 숫자. 연달아 맞으면 돌아가며 쓴다")] private TMP_Text[] damageTexts;
        [SerializeField, Min(0f)] private float damageRise = 70f;
        [SerializeField, Min(0f)] private float damageSpacing = 195f;

        [Header("바리케이드")]
        [SerializeField] private RectTransform boxRow;
        [SerializeField] private Image[] boxes;
        [SerializeField] private Sprite boxFull;
        [SerializeField] private Sprite boxBroken;
        [SerializeField] private Sprite boxEmpty;
        [SerializeField, Tooltip("다 부서졌을 때 가운데 상자가 튀어 오르는 만큼")] private Vector2 burstOffset = new(70f, 165f);
        [SerializeField, Min(0f), Tooltip("튀어 오른 상자끼리의 간격")] private float burstSpacing = 96f;
        [SerializeField, Min(1f)] private float burstScale = 2.5f;

        [Header("엄폐")]
        [SerializeField] private CanvasGroup coverHint;
        [SerializeField] private Image coverKey;
        [SerializeField, Tooltip("숨어 있는 동안의 키 색")] private Color coverOn = Color.yellow;
        [SerializeField, Range(0f, 1f), Tooltip("숨을 수 없을 때의 진하기")] private float coverBlocked = 0.35f;

        [Header("웨이브")]
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text waveLabel;
        [SerializeField, Tooltip("보스가 올 때만 켜는 글자")] private TMP_Text bossText;
        [SerializeField, Tooltip("웨이브가 바뀔 때 숫자가 나오는 자리. 글자는 그 아래에 붙는다")] private Vector2 calloutPosition = new(415f, -200f);
        [SerializeField, Min(1f)] private float calloutScale = 2.4f;
        [SerializeField, Min(0f), Tooltip("가운데에 머무는 시간(초)")] private float calloutHold = 0.7f;
        [SerializeField] private Image[] paws;
        [SerializeField] private Sprite pawOn;
        [SerializeField] private Sprite pawOff;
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
        [SerializeField, Tooltip("조준경과 가스 막대. 비워 두면 표시하지 않는다")] private AimMeters meters;

        [Header("남은 탄창 (탄약 숫자 옆)")]
        [SerializeField, Tooltip("아래부터 채운다")] private Image[] magazines;
        [SerializeField, Tooltip("막대 사이의 간격. 많으면 전체 높이에 맞춰 좁힌다")] private float magazineStep = 19f;
        [SerializeField] private float magazineHeight = 82f;
        [SerializeField] private Color magazineOn = Color.yellow;
        [SerializeField] private Color magazineOff = Color.gray;
        [SerializeField, Tooltip("이 탄창을 다 쓰면 다음 무기로 바뀐다")] private Color magazineLast = Color.red;

        [Header("탄약 조각 (조준점 둘레)")]
        [SerializeField] private Image[] pips;
        [SerializeField] private float pipRadius = 104f;
        [SerializeField, Tooltip("부채꼴 전체 각도")] private float pipArc = 150f;
        [SerializeField, Tooltip("부채꼴 가운데 방향. 0이 위, 180이 아래")] private float pipDirection = 180f;
        [SerializeField, Tooltip("조준경이 떠 있을 때의 반지름. 조각은 왼쪽으로 옮긴다")] private float scopePipRadius = 184f;
        [SerializeField, Tooltip("조준경이 떠 있을 때 조각 사이의 각도")] private float scopePipStep = 14f;

        private int selected = -1;
        private int shownSeconds = -1;
        private int shownPips = -1;
        private bool scoped;
        private int shownPaws = -1;
        private int shownHealth = -1;
        private int nextDamageText;
        private Vector2 damageHome;
        private Vector2 waveHome, labelHome;
        private Vector2[] boxHomes;
        private bool baseAlive;
        private Sequence callout, burst;
        private string bossLabel;
        private Color bossColor;

        public int WeaponCount => weapons.Length;

        private void Awake()
        {
            waveHome = waveText.rectTransform.anchoredPosition;
            labelHome = waveLabel.rectTransform.anchoredPosition;
            damageHome = damageTexts[0].rectTransform.anchoredPosition;
            boxHomes = Array.ConvertAll(boxes, box => box.rectTransform.anchoredPosition);
            foreach (TMP_Text text in damageTexts) text.gameObject.SetActive(false);
            bossLabel = bossText.text;
            bossColor = bossText.color;
            bossText.gameObject.SetActive(false);
        }

        public void SetHealth(float current, float max)
        {
            float ratio = Ratio(current, max);
            bool hurt = ratio < hpFill.fillAmount - 0.001f;
            hpFill.fillAmount = ratio;
            hpFill.sprite = ratio <= hpLowRatio ? hpLow : hpNormal;
            int health = Mathf.CeilToInt(Mathf.Max(0f, current));
            hpText.SetText("{0}", health);
            if (health < shownHealth) ShowDamage(shownHealth - health);
            shownHealth = health;
            if (hurt && !DOTween.IsTweening(portrait)) Punch(portrait, 0.14f); // 지속 피해에도 연출이 끊기지 않게
        }

        // 앞 숫자가 아직 떠 있으면 겹치지 않게 그 옆에 띄운다
        private void ShowDamage(int amount)
        {
            int slot = Array.FindIndex(damageTexts, t => !t.gameObject.activeSelf);
            if (slot < 0) slot = nextDamageText;
            nextDamageText = (slot + 1) % damageTexts.Length;
            TMP_Text text = damageTexts[slot];
            RectTransform rect = text.rectTransform;
            Vector2 from = damageHome + Vector2.right * (slot * damageSpacing);

            text.DOKill();
            rect.DOKill();
            text.gameObject.SetActive(true);
            text.SetText("-{0}", amount);
            text.alpha = 1f;
            rect.anchoredPosition = from;
            rect.DOScale(1f, 0.16f).From(1.7f).SetEase(Ease.OutBack).SetLink(text.gameObject);
            rect.DOAnchorPosY(from.y + damageRise, 0.8f).SetEase(Ease.OutCubic).SetLink(text.gameObject);
            text.DOFade(0f, 0.25f).SetDelay(0.55f).SetLink(text.gameObject).OnComplete(() => text.gameObject.SetActive(false));
        }

        /// <summary>
        /// 바리케이드 체력을 택배 상자로 표시한다. 반쯤 닳은 칸은 부서진 상자가 된다.
        /// 0이 되는 순간에는 상자가 모두 튀어나와 터지고 빈 칸만 남는다.
        /// </summary>
        public void SetBaseHealth(float current, float max)
        {
            bool broke = baseAlive && current <= 0f;
            baseAlive = current > 0f;
            burst?.Complete(true);
            if (broke)
            {
                BurstBoxes();
                return;
            }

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

        /// <summary>엄폐 키 안내. 숨어 있으면 키가 켜지고, 숨을 바리케이드가 없으면 흐려진다.</summary>
        public void SetCover(bool canHide, bool hiding)
        {
            coverHint.alpha = canHide ? 1f : coverBlocked;
            coverKey.color = hiding ? coverOn : Color.white;
        }

        private void BurstBoxes()
        {
            boxRow.DOKill(true);
            burst = DOTween.Sequence().SetLink(gameObject).OnComplete(() => burst = null);
            for (int i = 0; i < boxes.Length; i++)
            {
                Image box = boxes[i];
                RectTransform rect = box.rectTransform;
                Vector2 home = boxHomes[i];
                float side = i - (boxes.Length - 1) * 0.5f;
                bool odd = i % 2 == 1;
                float tilt = (odd ? 13f : -9f) - side * 3f;
                Vector2 center = boxHomes[boxes.Length / 2];
                Vector2 top = center + burstOffset + new Vector2(side * burstSpacing, odd ? 30f : 0f);

                box.sprite = boxBroken;
                burst.Insert(i * 0.04f, DOTween.Sequence()
                    .Append(rect.DOAnchorPos(top, 0.24f).SetEase(Ease.OutBack))
                    .Join(rect.DOScale(burstScale, 0.24f).SetEase(Ease.OutBack))
                    .Join(rect.DOLocalRotate(new Vector3(0f, 0f, tilt), 0.24f))
                    .AppendInterval(0.45f)
                    .Append(rect.DOAnchorPos(top + new Vector2(side * 45f, -190f), 0.38f).SetEase(Ease.InBack))
                    .Join(rect.DOLocalRotate(new Vector3(0f, 0f, tilt - side * 40f), 0.38f).SetEase(Ease.InQuad))
                    .Join(box.DOFade(0f, 0.16f).SetDelay(0.22f))
                    .AppendCallback(() =>
                    {
                        box.sprite = boxEmpty;
                        rect.anchoredPosition = home;
                        rect.localScale = Vector3.one;
                        rect.localRotation = Quaternion.identity;
                    })
                    .Append(box.DOFade(1f, 0.2f)));
            }
        }

        /// <summary>숫자가 가운데로 나와 크게 바뀐 뒤 제자리로 돌아간다. 보스를 알리는 동안에는 제자리에서 바뀐다.</summary>
        public void SetWave(int wave)
        {
            if (bossText.gameObject.activeSelf)
            {
                waveText.SetText("{0}", wave);
                Punch(waveText.rectTransform, 0.2f);
                return;
            }

            ResetCallout();
            RectTransform number = waveText.rectTransform, label = waveLabel.rectTransform;
            // 글자는 왼쪽 기준이라 커진 폭의 절반만큼 당겨야 숫자 아래 가운데에 온다
            Vector2 labelOut = calloutPosition + new Vector2(-waveLabel.preferredWidth * calloutScale * 0.5f, -138f);
            callout = DOTween.Sequence().SetLink(gameObject);
            callout.Append(number.DOAnchorPos(calloutPosition, 0.28f).SetEase(Ease.InCubic));
            callout.Join(number.DOScale(calloutScale * 0.8f, 0.28f).SetEase(Ease.InCubic));
            callout.Join(label.DOAnchorPos(labelOut, 0.28f).SetEase(Ease.InCubic));
            callout.Join(label.DOScale(calloutScale, 0.28f).SetEase(Ease.InCubic));
            callout.AppendCallback(() => waveText.SetText("{0}", wave));
            callout.Append(number.DOScale(calloutScale, 0.3f).From(calloutScale * 1.5f, false).SetEase(Ease.OutBack));
            callout.AppendInterval(calloutHold);
            callout.Append(number.DOAnchorPos(waveHome, 0.3f).SetEase(Ease.InOutCubic));
            callout.Join(number.DOScale(1f, 0.3f).SetEase(Ease.InOutCubic));
            callout.Join(label.DOAnchorPos(labelHome, 0.3f).SetEase(Ease.InOutCubic));
            callout.Join(label.DOScale(1f, 0.3f).SetEase(Ease.InOutCubic));
        }

        /// <summary>보스가 오기 직전에 부른다. 웨이브와 같은 자리에 크게 뜬다.</summary>
        public void ShowBoss()
        {
            ResetCallout();
            bossText.SetText(bossLabel);
            bossText.color = bossColor;
            bossText.gameObject.SetActive(true);
            bossText.alpha = 1f;
            callout = DOTween.Sequence().SetLink(gameObject);
            callout.Append(bossText.rectTransform.DOScale(1f, 0.28f).From(2.2f).SetEase(Ease.OutBack));
            callout.Append(bossText.rectTransform.DOPunchScale(Vector3.one * 0.12f, 1.4f, 5, 0.8f));
            callout.Append(bossText.DOFade(0f, 0.25f));
            callout.OnComplete(() => bossText.gameObject.SetActive(false));
        }

        /// <summary>웨이브 클리어처럼 같은 자리에 짧게 띄운다.</summary>
        /// <param name="detail">아래 줄에 작게 적는 글. 비워 두면 한 줄만 띄운다</param>
        public void ShowCallout(string message, string detail = null)
        {
            ResetCallout();
            bossText.SetText(string.IsNullOrEmpty(detail) ? message : $"{message}\n<size=55%>{detail}");
            bossText.color = Color.white;
            bossText.gameObject.SetActive(true);
            bossText.alpha = 1f;
            callout = DOTween.Sequence().SetLink(gameObject);
            callout.Append(bossText.rectTransform.DOScale(1f, 0.16f).From(1.5f).SetEase(Ease.OutBack));
            callout.AppendInterval(calloutHold);
            callout.Append(bossText.DOFade(0f, 0.16f));
            callout.OnComplete(RestoreBossText);
        }

        private void RestoreBossText()
        {
            bossText.gameObject.SetActive(false);
            bossText.SetText(bossLabel);
            bossText.color = bossColor;
        }

        // 도중에 끊겨도 바뀐 숫자가 제자리에 남게 끝까지 보낸다
        private void ResetCallout()
        {
            if (callout.IsActive()) callout.Complete(true);
            callout = null;
            waveText.rectTransform.DOKill(true);
        }

        /// <summary>보스까지 온 정도(0~1)를 발자국으로 표시한다.</summary>
        public void SetBossProgress(float ratio)
        {
            int count = Mathf.FloorToInt(Mathf.Clamp01(ratio) * paws.Length + 0.0001f);
            if (count == shownPaws) return;
            shownPaws = count;
            for (int i = 0; i < paws.Length; i++) paws[i].sprite = i < count ? pawOn : pawOff;
            if (count == paws.Length) Punch(paws[^1].rectTransform, 0.3f);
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

        /// <summary>버틴 시간을 보여준다. 카운트다운이 아니므로 임박 표시는 쓰지 않는다.</summary>
        public void SetElapsed(float seconds)
        {
            int total = Mathf.FloorToInt(Mathf.Max(0f, seconds));
            if (total == shownSeconds) return;
            shownSeconds = total;
            timeText.SetText("{0}:{1:00}", (float)(total / 60), (float)(total % 60));
            timeText.color = timeNormal;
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

        /// <summary>벌 스나이퍼를 모은 정도. 1이면 100%이고, 모으지 않을 때는 0을 넣는다. 매 프레임 불러도 된다.</summary>
        /// <param name="max">더 모을 수 없는 정도. 1.5면 150%까지 모인다</param>
        public void SetCharge(float ratio, float max = 1f)
        {
            if (meters == null) return;
            meters.SetCharge(ratio, max);
            if (scoped == ratio > 0f) return;
            scoped = !scoped;
            if (shownPips >= 0) LayoutPips(shownPips);
        }

        /// <summary>스컹크처럼 게이지를 쓰는 무기를 들었을 때 부른다. 매 프레임 불러도 된다.</summary>
        /// <param name="min">다시 뿌리는 데 필요한 최소량. 0이면 눈금이 없다</param>
        public void SetGauge(float current, float max, float min)
        {
            if (meters != null) meters.SetGauge(Ratio(current, max), Ratio(min, max));
        }

        /// <summary>게이지를 쓰지 않는 무기를 들었을 때 부른다.</summary>
        public void HideGauge()
        {
            if (meters != null) meters.HideGauge();
        }

        /// <param name="ammo">든 무기에 남은 탄약. 게이지 무기는 남은 게이지</param>
        /// <param name="ammoMax">든 무기의 최대 탄약. 0이면 탄약 조각을 숨긴다(게이지 무기)</param>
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

        /// <summary>남은 탄창을 막대로 보여준다. 다 쓰면 무기가 저절로 바뀐다.</summary>
        /// <param name="left">남은 탄창. 지금 끼운 것도 센다</param>
        /// <param name="total">처음에 가진 탄창. 0이면 막대를 숨긴다(게이지 무기)</param>
        public void SetMagazines(int left, int total)
        {
            int count = Mathf.Clamp(total, 0, magazines.Length);
            float step = count > 1 ? Mathf.Min(magazineStep, magazineHeight / (count - 1)) : 0f;
            for (int i = 0; i < magazines.Length; i++)
            {
                magazines[i].enabled = i < count;
                if (i >= count) continue;
                magazines[i].rectTransform.anchoredPosition = new Vector2(0f, (i - (count - 1) * 0.5f) * step);
                magazines[i].color = i >= left ? magazineOff : left == 1 ? magazineLast : magazineOn;
            }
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
            float radius = scoped ? scopePipRadius : pipRadius;
            float arc = scoped ? Mathf.Min(scopePipStep * (count - 1), 120f) : pipArc;
            float direction = scoped ? 90f : pipDirection;
            for (int i = 0; i < pips.Length; i++)
            {
                bool used = i < count;
                pips[i].gameObject.SetActive(used);
                if (!used) continue;
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                float angle = direction + Mathf.Lerp(-arc * 0.5f, arc * 0.5f, t);
                Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
                RectTransform rect = pips[i].rectTransform;
                rect.localRotation = rotation;
                rect.anchoredPosition = rotation * Vector3.up * radius;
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
