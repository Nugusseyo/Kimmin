using UnityEngine;

namespace JCJ
{
    /// <summary>큰 적이 쓰러져 몸이 땅에 닿는 순간 땅을 울린다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Enemy))]
    public sealed class DeathImpact : MonoBehaviour
    {
        [Tooltip("죽은 뒤 쓰러지는 애니메이션에서 몸이 땅에 닿을 때까지의 시간")]
        [SerializeField, Min(0)] internal float delay = 0.7f;
        [SerializeField, Range(0, 1)] private float strength = 0.85f;

        private Enemy enemy;
        private float timer;

        private void Awake() => enemy = GetComponent<Enemy>();

        private void Update()
        {
            if (enemy.State != EnemyState.Dead)
            {
                timer = delay;
                return;
            }
            if (timer <= 0f) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            EnemyEvents.RaiseGroundShaken(new GroundShakeInfo(GroundShakeKind.Impact, transform.position, strength));
        }
    }
}
