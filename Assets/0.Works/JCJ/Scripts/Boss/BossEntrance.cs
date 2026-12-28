using DG.Tweening;
using UnityEngine;

namespace JCJ
{
    /// <summary>하늘에서 떨어져 땅을 울리며 착지한다. 전체 길이는 EnemyData의 Spawn Duration을 따른다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyView))]
    public sealed class BossEntrance : EnemySpawnMotion
    {
        [Tooltip("화면 바로 위에서 시작해야 떨어지는 모습이 오래 보인다")]
        [SerializeField, Min(0)] private float fallHeight = 24f;
        [Tooltip("등장 시간 중 떨어지는 데 쓰는 비율. 나머지는 착지 반동")]
        [SerializeField, Range(0.1f, 0.9f)] private float fallRatio = 0.7f;
        [SerializeField, Range(0, 1)] private float landStrength = 1f;
        [Tooltip("떨어질 때 길어지고 착지할 때 눌리는 정도")]
        [SerializeField, Range(0, 0.5f)] private float squash = 0.22f;

        private EnemyView view;
        private Sequence sequence;

        private void Awake() => view = GetComponent<EnemyView>();

        public override void Play(Transform visual, float duration)
        {
            Stop();
            var ground = visual.localPosition;
            var scale = visual.localScale;
            visual.localPosition = ground + Vector3.up * fallHeight;
            view.SetBraced(true);

            var fall = duration * fallRatio;
            var stretched = Vector3.Scale(scale, new Vector3(1f - squash * 0.4f, 1f + squash, 1f - squash * 0.4f));
            sequence = DOTween.Sequence()
                .Append(visual.DOLocalMoveY(ground.y, fall).SetEase(Ease.InQuad))
                .Join(visual.DOScale(stretched, fall).SetEase(Ease.InQuad))
                .AppendCallback(() => Land(visual, scale))
                .Append(visual.DOPunchScale(Vector3.Scale(scale, new Vector3(squash, -squash, squash)),
                    duration - fall, 3, 0.6f))
                .SetTarget(visual).SetLink(gameObject);
        }

        public override void Stop()
        {
            if (sequence == null) return;
            sequence.Kill();
            sequence = null;
            view.SetBraced(false);
        }

        private void Land(Transform visual, Vector3 scale)
        {
            visual.localScale = scale;
            view.SetBraced(false);
            // 등장이 끝날 때까지 기다리면, 땅에 선 보스를 쏴도 한동안 그냥 지나간다. 약점은 패턴이 열 때만 맞는다.
            foreach (var body in GetComponentsInChildren<Collider>())
                if (!body.GetComponent<EnemyWeakPoint>()) body.enabled = true;
            EnemyEvents.RaiseGroundShaken(
                new GroundShakeInfo(GroundShakeKind.Impact, transform.position, landStrength));
        }
    }
}
