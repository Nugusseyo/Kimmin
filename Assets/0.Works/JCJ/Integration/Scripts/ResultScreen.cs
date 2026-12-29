using System.Collections;
using Kimmin.UI;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>처치 수와 번 골드를 세다가, 버텨 내거나 쓰러지면 결과 화면에 넘긴다.</summary>
    public sealed class ResultScreen : MonoBehaviour
    {
        [SerializeField] private SurvivalDirector director;
        [SerializeField] private GameOverScreen gameOver;

        [Tooltip("적이 물러나거나 환호하는 모습을 보여주고 창을 띄울 때까지의 시간")]
        [SerializeField, Min(0)] private float delay = 2f;

        private int kills;
        private int gold;

        private void OnEnable()
        {
            EnemyEvents.Killed += OnKilled;
            director.WaveRewarded += OnWaveRewarded;
            director.Cleared += OnCleared;
            director.Failed += OnFailed;
        }

        private void OnDisable()
        {
            EnemyEvents.Killed -= OnKilled;
            director.WaveRewarded -= OnWaveRewarded;
            director.Cleared -= OnCleared;
            director.Failed -= OnFailed;
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            kills++;
            gold += info.Gold;
        }

        private void OnWaveRewarded(int reward) => gold += reward;
        private void OnCleared() => StartCoroutine(ShowResult(true));
        private void OnFailed() => StartCoroutine(ShowResult(false));

        private IEnumerator ShowResult(bool cleared)
        {
            yield return new WaitForSeconds(delay);
            gameOver.Show(new RunResult(director.Wave, director.Elapsed, kills, gold, cleared));
        }
    }
}
