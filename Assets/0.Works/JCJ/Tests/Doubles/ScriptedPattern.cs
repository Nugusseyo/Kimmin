using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace JCJ.Tests
{
    /// <summary>테스트가 정한 순간에 끝나는 보스 패턴.</summary>
    public sealed class ScriptedPattern : BossPattern
    {
        private UniTaskCompletionSource<bool> running;

        /// <summary>시작할 때마다 받은 빠르기.</summary>
        public List<float> Speeds { get; } = new List<float>();

        public override UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            Speeds.Add(speed);
            running = new UniTaskCompletionSource<bool>();
            return running.Task.AttachExternalCancellation(token);
        }

        /// <param name="completed">플레이어가 저지했으면 false</param>
        public void Finish(bool completed) => running.TrySetResult(completed);
    }
}
