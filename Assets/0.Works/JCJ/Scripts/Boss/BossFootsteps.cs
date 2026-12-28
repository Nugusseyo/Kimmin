using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>걷는 동안 발이 땅에 닿을 때마다 약하게 땅을 울린다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyMover))]
    public sealed class BossFootsteps : MonoBehaviour
    {
        [Tooltip("왼발과 오른발 본. 모델을 바꾸면 다시 넣는다")]
        [SerializeField] internal Transform[] feet = Array.Empty<Transform>();
        [Tooltip("이 높이보다 올라갔다가 내려오면 한 걸음으로 친다")]
        [SerializeField, Min(0)] internal float liftHeight = 0.8f;
        [SerializeField, Min(0)] internal float plantHeight = 0.5f;
        [SerializeField, Range(0, 1)] private float strength = 0.45f;

        private EnemyMover mover;
        private bool[] lifted;

        private void Awake()
        {
            mover = GetComponent<EnemyMover>();
            lifted = new bool[feet.Length];
        }

        private void OnDisable() => Array.Clear(lifted, 0, lifted.Length);

        private void LateUpdate()
        {
            if (!mover.IsMoving) return;
            for (var i = 0; i < feet.Length; i++)
            {
                if (!feet[i]) continue;
                var position = feet[i].position;
                var height = position.y - transform.position.y;
                if (height > liftHeight) lifted[i] = true;
                else if (lifted[i] && height < plantHeight)
                {
                    lifted[i] = false;
                    position.y = transform.position.y;
                    EnemyEvents.RaiseGroundShaken(new GroundShakeInfo(GroundShakeKind.Step, position, strength));
                }
            }
        }
    }
}
