using System;
using DG.Tweening;
using Kimmin.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.Tutorial
{
    /// <summary>
    /// 튜토리얼 안내. 화면을 어둡게 하고 가리키는 곳만 밝혀, 말풍선과 손가락으로 할 일을 알려 준다.
    /// 게임이 흐르는 동안에는 화면 위쪽에 할 일을 짧게 적어 둔다.
    /// </summary>
    public class TutorialView : MonoBehaviour, ICanvasRaycastFilter
    {
        private const float FadeIn = 0.2f, FadeOut = 0.18f, CloseTime = 0.4f;
        private const float KeyPadding = 90f, KeyMin = 140f, KeyMax = 440f; // 키 이름 길이에 맞추는 판의 너비
        private const float KeyUsual = 290f; // 이보다 넓은 판은 손을 가리지 않게 바깥으로 민다
        // 어둠 그림에서 완전히 밝은 부분의 반지름 비율. 가리키는 곳이 이 안에 들어간다
        private const float ClearRatio = 0.62f;

        [Header("안내")]
        [SerializeField, Tooltip("어둠과 말풍선을 모두 담은 묶음")] private CanvasGroup window;
        [SerializeField, Tooltip("가운데가 뚫린 어둠. 텍스처의 Wrap Mode가 Clamp여야 한다")] private RawImage dark;
        [SerializeField, Min(0f), Tooltip("밝은 부분의 최소 반지름(1080p 기준 px)")] private float minRadius = 110f;
        [SerializeField, Tooltip("말하는 캐릭터와 말풍선")] private RectTransform speech;
        [SerializeField] private TMP_Text words;
        [SerializeField, Tooltip("화면 위쪽을 가리킬 때 말풍선을 내리는 거리")] private float speechDrop = 290f;
        [SerializeField, Tooltip("마지막 안내에만 나오는 버튼 묶음")] private GameObject menu;

        [Header("손가락")]
        [SerializeField, Tooltip("손끝이 놓이는 자리. 앵커는 왼쪽 아래")] private RectTransform pointer;
        [SerializeField, Tooltip("위아래로 움직이는 손 그림")] private RectTransform hand;
        [SerializeField, Tooltip("손 옆에 나오는 눌러야 하는 키")] private RectTransform keyCap;
        [SerializeField] private TMP_Text keyName;
        [SerializeField, Tooltip("손끝에서 키까지의 거리")] private Vector2 keyOffset = new(250f, 100f);

        [Header("할 일")]
        [SerializeField] private RectTransform goal;
        [SerializeField] private RectTransform goalKeyCap;
        [SerializeField] private TMP_Text goalKeyName;
        [SerializeField] private TMP_Text goalText;

        private RectTransform root;
        private Vector2 speechHome;
        private Rect target;
        private RectTransform clickable; // 어둠 아래에 있어도 누를 수 있는 단추
        private Func<string> cardKey, goalKey;

        private void Awake()
        {
            root = (RectTransform)transform;
            speechHome = speech.anchoredPosition;
            window.gameObject.SetActive(false);
            goal.gameObject.SetActive(false);
        }

        private void OnEnable() => GameKeys.Changed += RefreshKeys;
        private void OnDisable() => GameKeys.Changed -= RefreshKeys;

        /// <summary>화면의 한 곳을 가리키며 말한다.</summary>
        /// <param name="area">가리킬 곳(화면 픽셀)</param>
        /// <param name="key">눌러야 하는 키의 이름</param>
        /// <param name="pointAt">손가락이 가리킬 가로 위치. 0이면 왼쪽 끝, 1이면 오른쪽 끝</param>
        /// <param name="button">어둠 아래에 있어도 누를 수 있게 할 단추</param>
        public void Show(string message, Rect area, Func<string> key, float pointAt = 0.5f, RectTransform button = null)
        {
            float scale = root.localScale.x; // 캔버스 스케일러가 정한 1px의 크기
            target = new Rect(area.position / scale, area.size / scale);
            bool isHigh = target.center.y > root.rect.height * 0.65f;
            Open(message, key, isHigh);
            clickable = button;

            pointer.gameObject.SetActive(true);
            // 화면 위쪽에 있는 것은 아래에서 올려다보며 가리킨다
            float x = Mathf.Lerp(target.xMin, target.xMax, pointAt);
            pointer.anchoredPosition = new Vector2(x, isHigh ? target.yMin - 10f : target.yMax + 10f);
            hand.localRotation = Quaternion.Euler(0f, 0f, isHigh ? 180f : 0f);
            Vector2 side = keyOffset;
            side.x += Mathf.Max(0f, keyCap.sizeDelta.x - KeyUsual) * 0.5f;
            if (x > root.rect.width * 0.7f) side.x = -side.x;
            if (isHigh) side.y = -side.y;
            keyCap.anchoredPosition = side;

            float away = isHigh ? -26f : 26f;
            hand.DOKill();
            hand.DOAnchorPosY(away, 0.4f).From(Vector2.zero).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(hand.gameObject);
            keyCap.DOKill();
            keyCap.DOScale(1.1f, 0.4f).From(1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(keyCap.gameObject);

            // 밝은 부분이 넓은 데서 가리키는 곳으로 좁혀 든다
            dark.DOKill();
            DOVirtual.Float(5f, 1f, CloseTime, Light).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(dark).SetLink(dark.gameObject);
        }

        /// <summary>아무 곳도 가리키지 않고 말한 뒤 버튼을 고르게 한다.</summary>
        public void ShowMenu(string message)
        {
            Open(message, null, false);
            pointer.gameObject.SetActive(false);
            menu.SetActive(true);
            dark.DOKill();
            dark.uvRect = new Rect(0f, 0f, 0f, 0f); // 모서리의 검은 점으로 화면을 다 덮는다
        }

        private void Open(string message, Func<string> key, bool isLow)
        {
            HideGoal();
            clickable = null;
            words.text = message;
            cardKey = key;
            menu.SetActive(false);
            RefreshKeys();

            window.DOKill();
            window.gameObject.SetActive(true);
            window.DOFade(1f, FadeIn).From(0f).SetUpdate(true).SetLink(window.gameObject);
            speech.anchoredPosition = speechHome + (isLow ? Vector2.down * speechDrop : Vector2.zero);
            speech.DOKill();
            speech.DOScale(1f, 0.3f).From(0.7f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(speech.gameObject);
        }

        public void Hide()
        {
            window.DOKill();
            window.DOFade(0f, FadeOut).SetUpdate(true).SetLink(window.gameObject)
                .OnComplete(() => window.gameObject.SetActive(false));
        }

        /// <summary>어둠이 클릭을 막는 곳인지 정한다. 누르게 한 단추 위에서만 비켜 준다.</summary>
        public bool IsRaycastLocationValid(Vector2 point, Camera eye) =>
            clickable == null || !RectTransformUtility.RectangleContainsScreenPoint(clickable, point);

        // 그림 한 장을 화면보다 작게 놓고 바깥은 가장자리의 검은색을 늘여 채운다
        private void Light(float spread)
        {
            // 네모의 모서리까지 타원 안에 들어오도록 √2배로 잡는다
            float radiusX = Mathf.Max(minRadius, target.width * 0.5f * 1.42f) / ClearRatio * spread;
            float radiusY = Mathf.Max(minRadius, target.height * 0.5f * 1.42f) / ClearRatio * spread;
            Vector2 size = new(root.rect.width / (radiusX * 2f), root.rect.height / (radiusY * 2f));
            dark.uvRect = new Rect(0.5f - target.center.x / (radiusX * 2f), 0.5f - target.center.y / (radiusY * 2f), size.x, size.y);
        }

        /// <summary>게임이 흐르는 동안 화면 위쪽에 할 일을 적어 둔다.</summary>
        public void ShowGoal(string message, Func<string> key = null)
        {
            goalText.text = message;
            goalKey = key;
            goalKeyCap.gameObject.SetActive(key != null);
            RefreshKeys();

            goal.gameObject.SetActive(true);
            goal.DOKill();
            goal.DOScale(1f, 0.25f).From(0.7f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(goal.gameObject);
        }

        public void HideGoal() => goal.gameObject.SetActive(false);

        private void RefreshKeys()
        {
            if (cardKey != null)
            {
                keyName.text = cardKey();
                float width = keyName.GetPreferredValues(keyName.text).x + KeyPadding;
                keyCap.sizeDelta = new Vector2(Mathf.Clamp(width, KeyMin, KeyMax), keyCap.sizeDelta.y);
            }
            if (goalKey != null) goalKeyName.text = goalKey();
        }
    }
}
