using UnityEngine;

namespace JCJ
{
    /// <summary>확성기를 든 적에 붙인다. 공격 동작을 시작할 때마다 외쳤다고 알린다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Enemy), typeof(EnemyView))]
    public sealed class MegaphoneShout : MonoBehaviour
    {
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
            EnemyEvents.RaiseShouted(new ShoutInfo(enemy.HeadPosition, enemy.Data.IsBoss));
    }
}
