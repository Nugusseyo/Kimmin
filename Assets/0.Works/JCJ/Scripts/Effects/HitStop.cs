using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 약점이 부서지고 보스를 저지하거나 쓰러뜨리는 순간 시간을 잠깐 늦춘다. 씬에 하나만 둔다.
    /// 상점, 설정, 결과 화면이 시간을 멈추는 것이 먼저라서, 배율이 평소(조준 슬로우 중이면 그 배율)일 때만 시작하고
    /// 자기가 넣은 배율만 되돌린다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitStop : MonoBehaviour
    {
        [Serializable]
        internal struct Beat
        {
            [Range(0.01f, 1f)] public float timeScale;
            [Tooltip("실제로 흐르는 시간(초)")]
            [Min(0)] public float seconds;
        }

        [SerializeField] internal Beat weakPointBreak = new Beat { timeScale = 0.05f, seconds = 0.06f };
        [SerializeField] internal Beat chargeStopped = new Beat { timeScale = 0.05f, seconds = 0.15f };
        [SerializeField] internal Beat bossKilled = new Beat { timeScale = 0.25f, seconds = 0.8f };
        [Tooltip("약점이 잇달아 부서질 때 다음 멈칫까지 두는 간격(초)")]
        [SerializeField, Min(0)] internal float breakInterval = 0.3f;

        // 넣어 둔 배율. 0이면 쉬는 중이다.
        private float applied;
        private float seconds;
        private float elapsed;
        private float rested = float.MaxValue;

        private void OnEnable()
        {
            EnemyEvents.WeakPointHit += OnWeakPointHit;
            EnemyEvents.BossMoment += OnBossMoment;
            EnemyEvents.Killed += OnKilled;
        }

        private void OnDisable()
        {
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
            EnemyEvents.BossMoment -= OnBossMoment;
            EnemyEvents.Killed -= OnKilled;
            End();
        }

        private void Update() => Tick(Time.unscaledDeltaTime);

        internal void Tick(float unscaledDeltaTime)
        {
            if (applied == 0f)
            {
                rested += unscaledDeltaTime;
                return;
            }
            elapsed += unscaledDeltaTime;
            // 설정 화면은 닫힐 때 열리기 전의 배율(여기서 넣은 값)을 되돌려 놓으므로, 멈춘 동안은 놓지 않고 기다린다.
            if (Time.timeScale == 0f) return;
            if (elapsed >= seconds || Time.timeScale != applied) End();
        }

        private void OnWeakPointHit(WeakPointHitInfo info)
        {
            if (info.Broke && rested >= breakInterval) Play(weakPointBreak);
        }

        private void OnBossMoment(BossMomentInfo info)
        {
            if (info.Moment == BossMoment.ChargeStopped) Play(chargeStopped);
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            if (info.Data.IsBoss) Play(bossKilled);
        }

        // 이미 늦춘 동안에는 더 긴 것만 이어받는다. 처음부터 잰 시간을 그대로 써서 멈춤이 쌓이지 않는다.
        private void Play(Beat beat)
        {
            if (Time.timeScale != (applied == 0f ? SlowMotion.Scale : applied)) return;
            if (applied == 0f) elapsed = seconds = 0f;
            if (beat.seconds <= seconds) return;
            Time.timeScale = applied = beat.timeScale;
            seconds = beat.seconds;
        }

        private void End()
        {
            if (applied == 0f) return;
            if (Time.timeScale == applied) Time.timeScale = SlowMotion.Scale;
            applied = 0f;
            rested = 0f;
        }
    }
}
