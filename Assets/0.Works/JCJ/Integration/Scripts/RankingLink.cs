using Cysharp.Threading.Tasks;
using JCJ.Ranking;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>한 판의 생존 시간, 번 골드, 준 피해, 처치 수를 모아 판이 끝나는 순간 랭킹에 보낸다. 씬에 하나만 둔다.</summary>
    [DisallowMultipleComponent]
    public sealed class RankingLink : MonoBehaviour
    {
        [SerializeField] private SurvivalDirector director;

        private double gold;
        private double damage;
        private double kills;

        private void OnEnable()
        {
            EnemyEvents.Killed += OnKilled;
            EnemyEvents.BodyHit += OnBodyHit;
            EnemyEvents.WeakPointHit += OnWeakPointHit;
            director.WaveRewarded += OnWaveRewarded;
            director.Failed += Send;
            director.Cleared += Send;
        }

        private void OnDisable()
        {
            EnemyEvents.Killed -= OnKilled;
            EnemyEvents.BodyHit -= OnBodyHit;
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
            director.WaveRewarded -= OnWaveRewarded;
            director.Failed -= Send;
            director.Cleared -= Send;
        }

        // 결과 화면과 같은 시간을 보낸다. 보스가 살아 있는 동안에는 멈추므로 보스를 두고 버텨도 오르지 않는다.
        private void Send() => Rankings.Submit(new RunRecord(director.Elapsed, gold, damage, kills)).Forget();

        private void OnKilled(EnemyKilledInfo info)
        {
            gold += info.Gold;
            kills++;
        }
        private void OnWaveRewarded(int reward) => gold += reward;
        private void OnBodyHit(BodyHitInfo info) => damage += DealtTo(info.Enemy.Health);
        private void OnWeakPointHit(WeakPointHitInfo info) => damage += DealtTo(info.Enemy.Health);

        // 남은 체력보다 센 공격은 실제로 깎은 만큼만 센다.
        private static float DealtTo(EnemyHealth health) =>
            Mathf.Max(0f, health.RatioBeforeHit * health.Max - health.Current)
            + Mathf.Max(0f, health.ShieldRatioBeforeHit * health.ShieldMax - health.ShieldCurrent);
    }
}
