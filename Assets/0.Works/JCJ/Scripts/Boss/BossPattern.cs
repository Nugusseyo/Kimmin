using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>보스 패턴의 기반. 상속한 컴포넌트를 보스에 붙이고 BossController 목록에 넣으면 추가된다.</summary>
    public abstract class BossPattern : MonoBehaviour
    {
        [Tooltip("예고하는 동안 몸이 깜빡이는 색. 패턴마다 다르게 해 구분한다")]
        [SerializeField] internal Color telegraphColor = new Color(1f, 0.15f, 0.05f);
        [Tooltip("예고하는 동안 보스 체력바 아래에 보여줄 문구")]
        [SerializeField] internal string warning = "";

        /// <summary>시간을 재는 큰 공격이 끝날 때까지 남은 비율(1에서 0으로). 그 밖에는 0.</summary>
        public float CastRatio { get; protected set; }
        /// <summary>예고하는 동안에만 채워지는 문구.</summary>
        public string Warning { get; protected set; } = "";

        /// <returns>끝까지 실행하면 true, 플레이어가 저지하면 false(보스 기절)</returns>
        public abstract UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token);

        protected async UniTask Telegraph(AttackContext context, float seconds, CancellationToken token)
        {
            context.View.BeginTelegraph(seconds, telegraphColor);
            Warning = warning;
            try
            {
                await Wait(seconds, token);
            }
            finally
            {
                Warning = "";
                context.View.EndTelegraph();
            }
        }

        // 취소 즉시 정리되어야 풀에서 재사용된 보스에 이전 패턴이 영향을 주지 않는다.
        internal static UniTask Wait(float seconds, CancellationToken token) =>
            UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.DeltaTime, PlayerLoopTiming.Update, token, true);
    }
}
