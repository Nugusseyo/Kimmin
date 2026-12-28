using System.Collections;
using Kimmin.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>버텨 냈거나 쓰러졌을 때 결과를 보여주고, 단추나 Enter, R로 다시 시작한다.</summary>
    public sealed class ResultScreen : MonoBehaviour
    {
        [SerializeField] private SurvivalDirector director;
        [Tooltip("결과 창 위에 설정 화면이 열려 있으면 Enter와 R은 그쪽이 쓴다")]
        [SerializeField] private SettingsScreen settings;

        [Header("창")]
        [SerializeField] private GameObject window;
        [SerializeField] private Graphic plate;
        [SerializeField] private Graphic portrait;
        [Tooltip("이겼을 때만 얼굴 뒤에서 터지는 그림")]
        [SerializeField] private GameObject burst;
        [SerializeField] private Text title;
        [SerializeField] private Text timeText;
        [SerializeField] private Text killText;
        [SerializeField] private Text goldText;
        [SerializeField] private Button retry;

        [SerializeField] private Color clearedColor = new Color(0.13f, 0.62f, 0.92f);
        [SerializeField] private Color failedColor = new Color(0.86f, 0.14f, 0.24f);
        [Tooltip("적이 물러나거나 환호하는 모습을 보여주고 창을 띄울 때까지의 시간")]
        [SerializeField, Min(0)] private float delay = 2f;

        private int kills;
        private int gold;

        private void Awake()
        {
            window.SetActive(false);
            retry.onClick.AddListener(Restart);
        }

        private void OnEnable()
        {
            EnemyEvents.Killed += OnKilled;
            director.Cleared += OnCleared;
            director.Failed += OnFailed;
        }

        private void OnDisable()
        {
            EnemyEvents.Killed -= OnKilled;
            director.Cleared -= OnCleared;
            director.Failed -= OnFailed;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (!window.activeSelf || settings.IsOpen || keyboard == null) return;
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame) Restart();
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            kills++;
            gold += info.Gold;
        }

        private void OnCleared() => StartCoroutine(Show("끝까지 버텼다!", true));
        private void OnFailed() => StartCoroutine(Show("거리를 빼앗겼다…", false));

        private IEnumerator Show(string message, bool isCleared)
        {
            yield return new WaitForSeconds(delay);
            var seconds = Mathf.FloorToInt(director.Elapsed);
            title.text = message;
            timeText.text = $"{seconds / 60}:{seconds % 60:00}";
            killText.text = $"{kills}명";
            goldText.text = gold.ToString("N0");
            plate.color = isCleared ? clearedColor : failedColor;
            portrait.color = isCleared ? Color.white : Color.gray;
            burst.SetActive(isCleared);
            window.SetActive(true);
            GamePause.Set(true);
        }

        private static void Restart()
        {
            GamePause.Set(false);
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            // 빌드 목록에 넣지 않은 씬도 에디터에서 다시 시작할 수 있게 한다.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters());
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
