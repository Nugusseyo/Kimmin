using System.Collections.Generic;
using JCJ;
using JCJ.Integration;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>연인. 바리케이드의 상자를 다시 쌓아 주고, 그러는 김에 가까운 적도 몇 마리 처치하고 간다.</summary>
    [CreateAssetMenu(fileName = "Partner", menuName = "JYG/Item/Partner")]
    public class PartnerDataSO : InstantItemDataSO
    {
        [Header("연인")]
        [Tooltip("다시 쌓는 상자 묶음의 수. 바리케이드가 다 무너졌어도 쌓을 수 있다")]
        [SerializeField, Min(0)] private int boxCount = 2;
        [Tooltip("가까운 순서로 처치하는 적의 수. 보스는 처치하지 않는다")]
        [SerializeField, Min(0)] private int killCount = 3;
        [Tooltip("적에게 하나씩 날아가 처치하는 하트")]
        [SerializeField] private PartnerHeart heartPrefab;

        // 상자가 멀쩡하고 처치할 적도 없으면 할 일이 없다.
        public override bool CanUse(ItemUser user) => FindDamagedBarricade() != null || FindTargets(user).Count > 0;

        public override void Use(ItemUser user)
        {
            base.Use(user);

            BarricadeView barricade = FindDamagedBarricade();
            if (barricade != null) barricade.Rebuild(boxCount);

            List<Enemy> targets = FindTargets(user);
            for (int i = 0; i < targets.Count; i++)
                Instantiate(heartPrefab, user.EffectPosition, Quaternion.identity).Init(targets[i], i);
        }

        private List<Enemy> FindTargets(ItemUser user) =>
            EnemyQuery.FindNearest(user.transform.position, killCount, enemy => !enemy.Data.IsBoss);

        // 바리케이드가 없는 씬에서는 적만 처치한다.
        private static BarricadeView FindDamagedBarricade()
        {
            var barricade = FindAnyObjectByType<BarricadeView>();
            return barricade != null && barricade.IsDamaged ? barricade : null;
        }
    }
}
