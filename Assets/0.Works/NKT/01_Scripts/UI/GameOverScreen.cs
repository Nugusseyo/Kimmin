using DG.Tweening;
using Kimmin.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>한 판의 결과.</summary>
    public readonly struct RunResult
    {
        public readonly int Wave;
        public readonly float Seconds;
        public readonly int Kills;
        public readonly int Gold;
        /// <summary>끝까지 버텨 이겼는지.</summary>
        public readonly bool Cleared;

        public RunResult(int wave, float seconds, int kills, int gold, bool cleared = false)
        {
            Wave = wave;
            Seconds = seconds;
            Kills = kills;
            Gold = gold;
            Cleared = cleared;
        }
    }

    /// <summary>
    /// 졌을 때와 이겼을 때의 결과 화면. 판이 끝나면 Show를 한 번 부른다. 게임을 멈추고 결과를 보여준 뒤 다시 하기나 타이틀로 넘어간다.
    /// </summary>
    public class GameOverScreen : MonoBehaviour
    {
        private const string BestWaveKey = "record.bestWave";

        private enum Command { Retry, Title }

        [SerializeField, Tooltip("평소에는 꺼 두는 부분")] private CanvasGroup window;
        [SerializeField, Tooltip("왼쪽부터 다시 하기, 타이틀로")] private MenuButton[] items;
        [SerializeField, Tooltip("게임 오버 동안 Esc로 열리지 않게 끈다")] private SettingsScreen settings;
        [SerializeField, Tooltip("빌드 설정에도 들어 있어야 한다")] private string titleScene = "Title";

        [Header("결과")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField, Tooltip("웨이브 숫자 아래 글자")] private TMP_Text captionText;
        [SerializeField, Tooltip("이겼을 때의 제목. 졌을 때는 titleText에 적힌 대로 둔다")] private string clearTitle = "게임 클리어";
        [SerializeField] private string clearCaption = "웨이브 모두 버텼다";
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text killText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField, Tooltip("최고 기록일 때만 나오는 딱지")] private RectTransform badge;

        [Header("연출")]
        [SerializeField] private RectTransform title;
        [SerializeField] private RectTransform rays;
        [SerializeField] private RectTransform head;
        [SerializeField, Tooltip("결과와 버튼이 있는 아래 판")] private RectTransform band;
        [SerializeField, Tooltip("다른 씬으로 넘어갈 때 화면을 덮는 판")] private RectTransform cover;

        private int selected;
        private bool ready; // 연출 중에는 싸우던 입력이 버튼을 누르지 않게 막는다
        private bool leaving;

        public bool IsOpen { get; private set; }

        private bool CanChoose => ready && !leaving;

        private void Awake()
        {
            for (int i = 0; i < items.Length; i++) items[i].Bind(i, Point, Choose);
            window.gameObject.SetActive(false);
            cover.gameObject.SetActive(false);
        }

        // 다른 코드가 씬을 바꿔도 게임이 멈춘 상태로 남지 않게 한다
        private void OnDestroy()
        {
            if (IsOpen) Resume();
        }

        private void Update()
        {
            if (!IsOpen) return;
            Keyboard keys = Keyboard.current;
            if (keys == null || !CanChoose) return;
            if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) Select(selected + 1);
            else if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) Select(selected - 1);
            else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Choose(selected);
        }

        public void Show(in RunResult result)
        {
            if (IsOpen || leaving) return;
            IsOpen = true;
            if (settings != null) settings.enabled = false; // 열려 있으면 여기서 닫히며 시간을 되돌리므로 멈추기 전에 끈다
            Time.timeScale = 0f;
            GameKeys.SetEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Fill(result);
            PlayIntro(result.Wave, SaveBest(result.Wave));
        }

        /// <summary>튜토리얼처럼 화면을 보여 주기만 할 때 부른다. 기록을 남기지 않고, 게임을 멈추지 않으며, 버튼과 키도 듣지 않는다.</summary>
        /// <param name="order">캔버스 순서. 이보다 높은 캔버스는 이 화면 위에 나온다</param>
        public void Preview(in RunResult result, int order)
        {
            enabled = false;
            GetComponent<GraphicRaycaster>().enabled = false;
            GetComponent<Canvas>().sortingOrder = order;
            Fill(result);
            PlayIntro(result.Wave, false);
        }

        private void Fill(in RunResult result)
        {
            if (result.Cleared)
            {
                titleText.text = clearTitle;
                captionText.text = clearCaption;
            }
            int seconds = Mathf.FloorToInt(result.Seconds);
            timeText.text = $"{seconds / 60}:{seconds % 60:00}";
            killText.text = result.Kills.ToString("N0");
            goldText.text = result.Gold.ToString("N0");
            window.gameObject.SetActive(true);
            Select(0);
        }

        private static bool SaveBest(int wave)
        {
            if (wave <= PlayerPrefs.GetInt(BestWaveKey, 0)) return false;
            PlayerPrefs.SetInt(BestWaveKey, wave);
            PlayerPrefs.Save();
            return true;
        }

        private void PlayIntro(int wave, bool isBest)
        {
            badge.gameObject.SetActive(false);
            waveText.text = "0";

            Sequence intro = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            intro.Append(window.DOFade(1f, 0.15f).From(0f));
            intro.Insert(0.05f, title.DOScale(1f, 0.3f).From(1.8f).SetEase(Ease.OutBack));
            intro.Insert(0.2f, DOVirtual.Int(0, wave, 0.5f, value => waveText.SetText("{0}", value)).SetEase(Ease.OutQuad));
            intro.Insert(0.2f, waveText.transform.DOScale(1f, 0.5f).From(0.6f).SetEase(Ease.OutBack));
            intro.Insert(0.3f, head.DOScale(1f, 0.35f).From(0f).SetEase(Ease.OutBack));
            intro.Insert(0.4f, band.DOAnchorPosY(-band.rect.height, 0.35f).From().SetEase(Ease.OutCubic));
            if (isBest)
            {
                intro.InsertCallback(0.75f, () => badge.gameObject.SetActive(true));
                intro.Insert(0.75f, badge.DOScale(1f, 0.2f).From(2.2f).SetEase(Ease.InCubic));
            }
            intro.AppendCallback(() => ready = true);

            rays.DOLocalRotate(new Vector3(0f, 0f, -360f), 60f, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear).SetLoops(-1).SetUpdate(true).SetLink(rays.gameObject);
            head.DOLocalRotate(new Vector3(0f, 0f, 7f), 1.1f, RotateMode.LocalAxisAdd)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(head.gameObject);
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
            Leave((Command)index == Command.Retry ? SceneManager.GetActiveScene().name : titleScene);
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
                Debug.LogError($"[GameOverScreen] '{scene}' 씬을 열 수 없다. 빌드 설정에 넣었는지 볼 것", this);
                return;
            }
            leaving = true;
            cover.gameObject.SetActive(true);
            cover.anchoredPosition = Vector2.left * cover.rect.width;
            cover.DOAnchorPosX(0f, 0.45f).SetEase(Ease.InOutCubic).SetUpdate(true).SetLink(cover.gameObject)
                .OnComplete(() =>
                {
                    Resume();
                    SceneManager.LoadScene(scene);
                });
        }

        private void Resume()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            GameKeys.SetEnabled(true);
        }
    }
}
