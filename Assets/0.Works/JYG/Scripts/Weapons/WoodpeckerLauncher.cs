using JCJ;
using JYG.Items;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 적에게 붙어 쪼는 딱따구리를 날려 보내는 런처. ChainCount가 있으면 붙은 적의 둘레에 있는 적에게도 새가 날아간다.
    /// 쉴드를 가진 적은 한 번만 쪼아도 쉴드가 다 깨진다. 궁극기를 쓰면 딱따구리 떼가 돌격한다.
    /// </summary>
    public class WoodpeckerLauncher : Launcher
    {
        [Tooltip("붙은 적에게서 이 거리(m) 안에 있는 적에게만 새가 더 날아간다")]
        [SerializeField, Min(0f)] private float chainRange = 8f;

        [Header("궁극기")]
        [SerializeField] private WoodpeckerRushDataSO rush;

        public override UltimateDataSO Ultimate => rush;
        public override ShieldRule ShieldRule => ShieldRule.Break;

        public override void ExecuteUltimate(float power)
        {
            new WoodpeckerRush(rush, this, power, MuzzlePosition, transform.forward).Launch();
            base.ExecuteUltimate(power);
        }

        protected override void ShootOne(Vector3 origin, Quaternion rotation, AimTarget target, float distance)
        {
            var woodpecker = (Woodpecker)Instantiate(Data.ProjectilePrefab, origin, rotation);
            woodpecker.SetPecks(PeckCount, PeckRate);
            woodpecker.ShieldRule = ShieldRule;
            woodpecker.Landed += Chain;
            woodpecker.Init(Damage, ProjectileSpeed, target, distance, RaiseHit);
        }

        private void Chain(Enemy first)
        {
            if (ChainCount <= 0) return;

            Vector3 center = first.AttachPoint.position;
            foreach (Enemy enemy in EnemyQuery.FindNearest(center, ChainCount, enemy =>
                enemy != first && Vector3.Distance(enemy.AttachPoint.position, center) <= chainRange))
                SendBird(center, enemy);
        }

        private void SendBird(Vector3 from, Enemy enemy)
        {
            RushWoodpecker bird = Instantiate(rush.BirdPrefab, from, Quaternion.identity);
            EnemyHealth health = enemy.Health;
            float damage = Damage;
            int pecks = PeckCount;

            bird.Attack(enemy, WoodpeckerRush.GetBody(enemy), enemy.AttachPoint.position, 0f, PeckRate, () =>
            {
                health.TakeDamage(new DamageInfo(damage, bird.transform.position, bird.transform.forward, shield: ShieldRule));
                RaiseHit();
                pecks--;
                return health.IsAlive && pecks > 0;
            });
        }
    }
}
