using UnityEngine;

namespace JCJ
{
    /// <summary>공격할 때마다 종류를 알린다. 소리와 효과가 이 이벤트를 듣는다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Enemy), typeof(EnemyView))]
    public sealed class AttackAnnouncer : MonoBehaviour
    {
        [SerializeField] internal AttackKind kind;
        [Tooltip("쏘는 적의 총구. 넣으면 쏘는 순간 총구에서 알리고, 비우면 휘두르기 시작할 때 머리 높이에서 알린다")]
        [SerializeField] internal Transform source;

        private Enemy enemy;
        private EnemyView view;
        private float timer;
        private bool pending;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            view = GetComponent<EnemyView>();
        }

        private void OnEnable() => view.AttackPlayed += OnAttackPlayed;

        private void OnDisable()
        {
            view.AttackPlayed -= OnAttackPlayed;
            pending = false;
        }

        private void OnAttackPlayed()
        {
            pending = source;
            timer = view.AttackLead;
            if (!source) Announce(enemy.HeadPosition);
        }

        // 애니메이션이 총구를 옮긴 뒤에 위치를 읽는다.
        private void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            if (!pending) return;
            timer -= deltaTime;
            if (timer > 0f && enemy.IsAlive) return;
            pending = false;
            if (enemy.IsAlive) Announce(source.position);
        }

        private void Announce(Vector3 position) =>
            EnemyEvents.RaiseAttacked(new EnemyAttackInfo(enemy, kind, position));
    }
}
