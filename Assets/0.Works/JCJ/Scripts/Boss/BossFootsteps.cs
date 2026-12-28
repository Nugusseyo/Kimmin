using UnityEngine;

namespace JCJ
{
    /// <summary>걷는 동안 발이 땅에 닿을 때마다 약하게 땅을 울린다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GroundImpact), typeof(EnemyMover))]
    public sealed class BossFootsteps : MonoBehaviour
    {
        [SerializeField] internal Transform[] feet = System.Array.Empty<Transform>();
        [Tooltip("이 높이보다 올라갔다가 내려오면 한 걸음으로 친다")]
        [SerializeField, Min(0)] internal float liftHeight = 0.8f;
        [SerializeField, Min(0)] internal float plantHeight = 0.5f;
        [SerializeField, Range(0, 1)] private float strength = 0.28f;

        private GroundImpact impact;
        private EnemyMover mover;
        private bool[] lifted;

        private void Awake()
        {
            impact = GetComponent<GroundImpact>();
            mover = GetComponent<EnemyMover>();
            lifted = new bool[feet.Length];
        }

        private void OnDisable() => System.Array.Clear(lifted, 0, lifted.Length);

        private void LateUpdate()
        {
            if (!mover.IsMoving) return;
            for (var i = 0; i < feet.Length; i++)
            {
                var height = feet[i].position.y - transform.position.y;
                if (height > liftHeight) lifted[i] = true;
                else if (lifted[i] && height < plantHeight)
                {
                    lifted[i] = false;
                    var position = feet[i].position;
                    position.y = transform.position.y;
                    impact.Play(position, strength);
                }
            }
        }
    }
}
