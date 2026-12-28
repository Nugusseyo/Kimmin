using DG.Tweening;
using UnityEngine;

namespace JCJ
{
    /// <summary>하늘에서 떨어져 땅을 울리며 착지한다. 전체 길이는 EnemyData의 Spawn Duration을 따른다.</summary>
    [DisallowMultipleComponent]
    public sealed class BossEntrance : EnemySpawnMotion
    {
        [SerializeField, Min(0)] private float fallHeight = 32f;
        [Tooltip("등장 시간 중 떨어지는 데 쓰는 비율. 나머지는 착지 반동")]
        [SerializeField, Range(0.1f, 0.9f)] private float fallRatio = 0.55f;
        [SerializeField, Range(0, 1)] private float landStrength = 1f;
        [SerializeField, Range(0, 0.5f)] private float squash = 0.22f;

        private Sequence sequence;

        public override void Play(Transform visual, float duration)
        {
            Stop();
            var ground = visual.localPosition;
            var scale = visual.localScale;
            visual.localPosition = ground + Vector3.up * fallHeight;

            var fall = duration * fallRatio;
            sequence = DOTween.Sequence()
                .Append(visual.DOLocalMoveY(ground.y, fall).SetEase(Ease.InQuad))
                .AppendCallback(Land)
                .Append(visual.DOPunchScale(Vector3.Scale(scale, new Vector3(squash, -squash, squash)),
                    duration - fall, 3, 0.6f));
        }

        public override void Stop()
        {
            sequence?.Kill();
            sequence = null;
        }

        private void Land() => EnemyEvents.RaiseGroundShaken(
            new GroundShakeInfo(GroundShakeKind.Impact, transform.position, landStrength));
    }
}
