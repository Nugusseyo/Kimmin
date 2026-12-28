using UnityEngine;

namespace JCJ
{
    /// <summary>공격 동작을 시작할 때마다 종류를 알린다. 소리와 효과가 이 이벤트를 듣는다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Enemy), typeof(EnemyView))]
    public sealed class AttackAnnouncer : MonoBehaviour
    {
        [SerializeField] internal AttackKind kind;
        [Tooltip("소리가 나는 위치(총구 등). 비우면 머리 높이")]
        [SerializeField] internal Transform source;

        private Enemy enemy;
        private EnemyView view;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            view = GetComponent<EnemyView>();
        }

        private void OnEnable() => view.AttackPlayed += OnAttackPlayed;

        private void OnDisable() => view.AttackPlayed -= OnAttackPlayed;

        private void OnAttackPlayed() =>
            EnemyEvents.RaiseAttacked(new EnemyAttackInfo(kind, source ? source.position : enemy.HeadPosition));
    }
}
