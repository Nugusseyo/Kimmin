using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>
    /// 보스가 나타나는 순간 화면을 가로지르는 띠. 위아래 띠가 좌우에서 엇갈려 들어오고, 그 사이가 벌어지며 글자가 켜진다.
    /// 아래 띠는 위 띠를 뒤집은 것이라 글자도 거꾸로 흐른다. 보스가 땅에 내려설 때(약 1.5초) 빠져나가 얼굴을 가리지 않는다.
    /// </summary>
    public class BossEntrance : MonoBehaviour
    {
        private const string Word = "WARNING";

        [Header("위아래 띠")]
        [SerializeField, Tooltip("왼쪽에서 들어오는 띠")] private RectTransform topStrip;
        [SerializeField, Tooltip("오른쪽에서 들어오는 띠. 180도 돌려 둔다")] private RectTransform bottomStrip;
        [SerializeField, Tooltip("띠를 따라 되풀이하는 작은 글자")] private TMP_Text[] words;
        [SerializeField, Tooltip("글자 사이의 작은 표지판")] private WarningMarks[] marks;
        [SerializeField, Tooltip("글자와 같은 빠르기로 흐르는 빗금과 점선")] private HazardStripes[] stripes;
        [SerializeField, Tooltip("글자 뒤에서 천천히 흐르는 굵은 빗금")] private HazardStripes[] shades;
        [SerializeField, Tooltip("띠를 훑고 지나가는 빛")] private HazardStripes[] glints;

        [Header("가운데")]
        [SerializeField, Tooltip("두 띠 사이의 비치는 바탕")] private Image center;
        [SerializeField, Tooltip("바탕에 깔린 벌집 무늬")] private HexPattern pattern;
        [SerializeField, Tooltip("가운데의 알림. 표식과 글자를 모두 담은 묶음")] private CanvasGroup sign;
        [SerializeField, Tooltip("글자 뒤에 어긋나게 겹친 붉은 그림자")] private RectTransform titleShadow;
        [SerializeField, Tooltip("글자 양옆의 마름모 표식")] private BossEmblem[] emblems;

        [Header("시간(초)")]
        [SerializeField, Min(0.01f), Tooltip("띠가 들어오는 시간")] private float slideTime = 0.28f;
        [SerializeField, Min(0.01f), Tooltip("가운데가 벌어지는 시간")] private float openTime = 0.16f;
        [SerializeField, Min(0f), Tooltip("글자가 켜진 뒤 머무는 시간")] private float holdTime = 1.15f;
        [SerializeField, Min(0.01f), Tooltip("띠가 빠져나가는 시간")] private float leaveTime = 0.24f;
        [SerializeField, Min(0.01f), Tooltip("물결 하나가 가운데에서 화면 끝까지 퍼지는 시간")] private float waveTime = 0.55f;

        [Header("흐름")]
        [SerializeField, Tooltip("띠의 글자와 빗금이 흐르는 속도(px/초)")] private float flowSpeed = 90f;
        [SerializeField, Min(1f), Tooltip("들어오고 나갈 때 흐름이 빨라지는 배수")] private float rush = 12f;
        [SerializeField, Min(0f), Tooltip("띠에 되풀이하는 글자 사이의 간격(px)")] private float wordGap = 86f;
        [SerializeField, Range(0f, 1f), Tooltip("머무는 동안 가운데 바탕이 짙어지는 정도")] private float pulse = 0.12f;

        private Sequence sequence;
        private Vector2 shadowHome;
        private float centerAlpha;
        private float wordStep;
        private float wordWidth;
        private float flow;
        private float hurry = 1f;

        private void Awake()
        {
            centerAlpha = center.color.a;
            shadowHome = titleShadow.anchoredPosition;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            sequence?.Kill();
            FillWords();

            float width = topStrip.rect.width;
            RectTransform middle = center.rectTransform;
            Place(topStrip, -width);
            Place(bottomStrip, width);
            middle.localScale = new Vector3(1f, 0f, 1f);
            SetCenterAlpha(centerAlpha);
            sign.alpha = 0f;
            titleShadow.anchoredPosition = shadowHome;
            pattern.Wave = -width;
            hurry = rush;
            foreach (BossEmblem emblem in emblems)
            {
                emblem.Pulse = 1f;
                emblem.transform.localScale = Vector3.zero;
            }

            float opened = slideTime * 0.6f;
            float lit = opened + openTime * 0.7f;
            float leaving = lit + holdTime;
            sequence = DOTween.Sequence().SetLink(gameObject);
            sequence.Insert(0f, topStrip.DOAnchorPosX(0f, slideTime).SetEase(Ease.OutQuart));
            sequence.Insert(0f, bottomStrip.DOAnchorPosX(0f, slideTime).SetEase(Ease.OutQuart));
            sequence.Insert(slideTime * 0.5f, DOTween.To(() => hurry, value => hurry = value, 1f, 0.35f).SetEase(Ease.OutCubic));
            sequence.Insert(opened, middle.DOScaleY(1f, openTime).SetEase(Ease.OutCubic));
            LightTitle(lit);
            LightEmblems(lit);
            Glint(slideTime, 0.5f);
            Wave(lit);
            Wave(lit + waveTime);
            sequence.Insert(lit + 0.3f, center.DOFade(Mathf.Clamp01(centerAlpha + pulse), 0.3f).SetEase(Ease.InOutSine).SetLoops(2, LoopType.Yoyo));

            sequence.Insert(leaving, sign.DOFade(0f, 0.1f));
            sequence.Insert(leaving + 0.05f, middle.DOScaleY(0f, 0.12f).SetEase(Ease.InCubic));
            sequence.Insert(leaving, DOTween.To(() => hurry, value => hurry = value, rush, 0.3f).SetEase(Ease.InCubic));
            sequence.Insert(leaving + 0.1f, topStrip.DOAnchorPosX(width, leaveTime).SetEase(Ease.InCubic));
            sequence.Insert(leaving + 0.1f, bottomStrip.DOAnchorPosX(-width, leaveTime).SetEase(Ease.InCubic));
            sequence.OnComplete(() => gameObject.SetActive(false));
        }

        private void Update()
        {
            flow += flowSpeed * hurry * Time.deltaTime;
            float start = wordStep - Mathf.Repeat(flow, wordStep);
            foreach (TMP_Text text in words)
                text.rectTransform.anchoredPosition = new Vector2(start, text.rectTransform.anchoredPosition.y);
            foreach (WarningMarks mark in marks) mark.Place(wordStep, start + wordWidth + wordGap * 0.5f);
            foreach (HazardStripes stripe in stripes) stripe.Offset = -flow;
            foreach (HazardStripes shade in shades) shade.Offset = -flow * 0.45f;
            pattern.Flow = flow * 0.2f;
        }

        // 고장 난 전광판처럼 한 번 깜빡이며 켜지고, 그동안 붉은 그림자가 어긋나 흔들린다.
        private void LightTitle(float at)
        {
            sequence.Insert(at, sign.transform.DOScale(1f, 0.22f).From(1.5f, false).SetEase(Ease.OutBack));
            sequence.Insert(at, sign.DOFade(1f, 0.06f));
            sequence.Insert(at + 0.1f, sign.DOFade(0.2f, 0.04f));
            sequence.Insert(at + 0.17f, sign.DOFade(1f, 0.04f));
            sequence.Insert(at, titleShadow.DOAnchorPosX(shadowHome.x, 0.34f).From(new Vector2(-34f, shadowHome.y), false).SetEase(Ease.OutElastic));
        }

        private void LightEmblems(float at)
        {
            for (int i = 0; i < emblems.Length; i++)
            {
                BossEmblem emblem = emblems[i];
                float turn = i % 2 == 0 ? 180f : -180f;
                sequence.Insert(at, emblem.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack));
                sequence.Insert(at, emblem.transform.DOLocalRotate(Vector3.zero, 0.3f).From(new Vector3(0f, 0f, turn), false).SetEase(Ease.OutCubic));
                sequence.Insert(at + 0.24f, DOTween.To(() => emblem.Pulse, value => emblem.Pulse = value, 1f, waveTime * 0.8f)
                    .From(0f, false).SetEase(Ease.OutCubic).SetLoops(2, LoopType.Restart));
            }
        }

        private void Wave(float at)
        {
            float reach = ((RectTransform)transform).rect.width * 0.5f + 300f;
            sequence.Insert(at, DOTween.To(() => pattern.Wave, value => pattern.Wave = value, reach, waveTime).From(0f, false).SetEase(Ease.OutSine));
        }

        private void Glint(float at, float duration)
        {
            foreach (HazardStripes glint in glints)
            {
                float reach = glint.rectTransform.rect.width + 400f;
                glint.Offset = 0f;
                sequence.Insert(at, DOTween.To(() => glint.Offset, value => glint.Offset = value, reach, duration).SetEase(Ease.InOutSine).SetLoops(2, LoopType.Restart));
            }
        }

        // 화면이 아무리 넓어도 띠가 비지 않게 폭에 맞춰 글자를 채운다.
        // 글자가 한 칸씩 흘러도 띠 밖으로 나오지 않게, 띠를 화면 양옆으로 한 칸 넘게 더 길게 둔다.
        private void FillWords()
        {
            string unit = $"{Word}<space={wordGap}>";
            wordWidth = words[0].GetPreferredValues(Word).x;
            wordStep = words[0].GetPreferredValues(unit + Word).x - wordWidth;
            float screen = ((RectTransform)transform).rect.width;
            int count = Mathf.CeilToInt(screen / wordStep) + 1;
            float extra = (count + 1) * wordStep - screen;
            topStrip.sizeDelta = new Vector2(extra, topStrip.sizeDelta.y);
            bottomStrip.sizeDelta = new Vector2(extra, bottomStrip.sizeDelta.y);
            StringBuilder line = new();
            for (int i = 0; i < count; i++) line.Append(unit);
            foreach (TMP_Text text in words) text.SetText(line);
        }

        private void SetCenterAlpha(float alpha)
        {
            Color color = center.color;
            color.a = alpha;
            center.color = color;
        }

        private static void Place(RectTransform strip, float x) => strip.anchoredPosition = new Vector2(x, strip.anchoredPosition.y);
    }
}
