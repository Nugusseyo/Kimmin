using DG.Tweening;
using JCJ.Integration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Kimmin.UI
{
    /// <summary>타이틀 화면. 위아래 키나 마우스로 메뉴를 고른다.</summary>
    public class TitleScreen : MonoBehaviour
    {
        private enum Command { Play, Tutorial, Ranking, Settings, Quit }

        [Header("메뉴")]
        [SerializeField, Tooltip("위에서부터 게임 시작, 튜토리얼, 랭킹, 설정, 나가기")] private MenuButton[] items;
        [SerializeField] private SettingsScreen settings;
        [SerializeField, Tooltip("랭킹을 처음 누를 때 만드는 화면")] private RankingScreen rankingPrefab;
        [SerializeField, Tooltip("게임 시작을 누르면 여는 씬. 빌드 설정에도 들어 있어야 한다")] private string gameScene = "NKT";
        [SerializeField, Tooltip("튜토리얼을 누르면 여는 씬. 빌드 설정에도 들어 있어야 한다")] private string tutorialScene = "Tutorial";

        [Header("연출")]
        [SerializeField] private RectTransform panel;
        [SerializeField] private RectTransform logo;
        [SerializeField, Tooltip("다른 씬으로 넘어갈 때 화면을 덮는 판")] private RectTransform cover;
        [SerializeField, Tooltip("천천히 흔들리는 빛줄기")] private RectTransform[] beams;
        [SerializeField, Tooltip("마우스를 따라 조금씩 움직이는 그림. 뒤에 있는 것부터")] private RectTransform[] layers;
        [SerializeField, Tooltip("맨 앞 그림이 움직이는 거리(px)")] private float drift = 26f;

        private Vector2[] layerHomes;
        private Vector2 look;
        private int selected;
        private int busyUntil; // 세팅을 닫은 입력이 메뉴에 또 먹지 않게 한다
        private bool leaving;
        private RankingScreen ranking;

        private bool CanChoose => !leaving && !settings.IsOpen && Time.frameCount > busyUntil;

        private void Awake()
        {
            layerHomes = new Vector2[layers.Length];
            for (int i = 0; i < layers.Length; i++) layerHomes[i] = layers[i].anchoredPosition;
            for (int i = 0; i < items.Length; i++) items[i].Bind(i, Point, Choose);
            cover.gameObject.SetActive(false);
            settings.OpenChanged += OnSettingsChanged;
        }

        private void OnDestroy()
        {
            if (settings != null) settings.OpenChanged -= OnSettingsChanged;
        }

        private void Start()
        {
            // 게임에서 멈추거나 커서를 숨긴 채로 돌아와도 메뉴를 쓸 수 있게 한다
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            for (int i = 0; i < beams.Length; i++)
                beams[i].DOLocalRotate(new Vector3(0f, 0f, i % 2 == 0 ? 5f : -5f), 5f + i * 1.3f, RotateMode.LocalAxisAdd)
                    .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(beams[i].gameObject);

            panel.DOAnchorPosX(-900f, 0.4f).From().SetEase(Ease.OutCubic).SetUpdate(true).SetLink(panel.gameObject);
            logo.DOScale(0f, 0.35f).From().SetDelay(0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(logo.gameObject);
            for (int i = 0; i < items.Length; i++) items[i].PlayIntro(0.3f + i * 0.07f);
            Select(0);
        }

        private void Update()
        {
            MoveLayers();
            Keyboard keys = Keyboard.current;
            if (keys == null || !CanChoose) return;
            if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) Select(selected + 1);
            else if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) Select(selected - 1);
            else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Choose(selected);
        }

        public void Point(int index)
        {
            if (CanChoose && index != selected) Select(index);
        }

        public void Choose(int index)
        {
            if (!CanChoose) return;
            Select(index);
            items[index].PlayChoose();
            switch ((Command)index)
            {
                case Command.Play:
                    Leave(gameScene);
                    break;
                case Command.Tutorial:
                    Leave(tutorialScene);
                    break;
                case Command.Ranking:
                    if (!ranking) ranking = Instantiate(rankingPrefab);
                    ranking.Open(this); // 닫힐 때까지 이 화면의 키 입력을 멈춘다
                    break;
                case Command.Settings:
                    settings.Open();
                    break;
                case Command.Quit:
                    Quit();
                    break;
            }
        }

        private void Select(int index)
        {
            selected = (index + items.Length) % items.Length;
            for (int i = 0; i < items.Length; i++) items[i].SetSelected(i == selected);
        }

        private void Leave(string scene)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"[TitleScreen] '{scene}' 씬을 열 수 없다. 빌드 설정에 넣었는지 볼 것", this);
                return;
            }
            leaving = true;
            settings.enabled = false; // 화면이 덮이는 동안 Esc로 세팅이 열리지 않게
            cover.gameObject.SetActive(true);
            cover.anchoredPosition = Vector2.left * cover.rect.width;
            cover.DOAnchorPosX(0f, 0.45f).SetEase(Ease.InOutCubic).SetLink(cover.gameObject)
                .OnComplete(() => SceneManager.LoadScene(scene));
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnSettingsChanged(bool open)
        {
            if (!open) busyUntil = Time.frameCount;
        }

        private void MoveLayers()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 point = mouse.position.ReadValue();
            Vector2 target = new(Mathf.Clamp(point.x / Screen.width * 2f - 1f, -1f, 1f), Mathf.Clamp(point.y / Screen.height * 2f - 1f, -1f, 1f));
            look = Vector2.Lerp(look, target, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            for (int i = 0; i < layers.Length; i++)
                layers[i].anchoredPosition = layerHomes[i] - look * (drift * (i + 1) / layers.Length);
        }
    }
}
