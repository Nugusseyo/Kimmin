using System.Collections;
using Kimmin.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>버텨 내면 결과를 보여주고, 단추나 Enter, R로 다시 시작한다. 쓰러지면 게임 오버 화면에 넘긴다.</summary>
    public sealed class ResultScreen : MonoBehaviour
    {
        [SerializeField] private SurvivalDirector director;
        [Tooltip("결과 창 위에 설정 화면이 열려 있으면 Enter와 R은 그쪽이 쓴다")]
        [SerializeField] private SettingsScreen settings;
        [SerializeField] private GameOverScreen gameOver;

        [Header("창")]
        [SerializeField] private GameObject window;
        [SerializeField] private Text timeText;
        [SerializeField] private Text killText;
        [SerializeField] private Text goldText;
        [SerializeField] private Button retry;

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

        private void OnCleared() => StartCoroutine(ShowCleared());
        private void OnFailed() => StartCoroutine(ShowFailed());

        private IEnumerator ShowFailed()
        {
            yield return new WaitForSeconds(delay);
            gameOver.Show(new RunResult(director.Wave, director.Elapsed, kills, gold));
        }

        private IEnumerator ShowCleared()
        {
            yield return new WaitForSeconds(delay);
            var seconds = Mathf.FloorToInt(director.Elapsed);
            timeText.text = $"{seconds / 60}:{seconds % 60:00}";
            killText.text = $"{kills}명";
            goldText.text = gold.ToString("N0");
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
