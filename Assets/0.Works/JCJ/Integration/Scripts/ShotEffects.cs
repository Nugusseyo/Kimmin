using System.Collections.Generic;
using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 상점에는 있지만 JYG 무기에는 아직 없는 능력(폭발, 관통)을 명중한 자리에서 대신 처리한다.
    /// 무기 쪽에 같은 기능이 생기면 이 컴포넌트만 떼면 된다.
    /// </summary>
    public sealed class ShotEffects : MonoBehaviour
    {
        private sealed class ByDistance : IComparer<RaycastHit>
        {
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private static readonly ByDistance Nearest = new ByDistance();

        [SerializeField] private EnemySpawner spawner;
        [Tooltip("반경 1m로 만든 폭발 연출. 실제 반경만큼 키워서 재생한다")]
        [SerializeField] private ParticleSystem blastEffect;
        [SerializeField] private GameSounds sounds;
        [SerializeField, Min(0)] private float pierceRange = 25f;

        private readonly RaycastHit[] rays = new RaycastHit[32];
        private readonly HashSet<Enemy> struck = new HashSet<Enemy>();
        private readonly List<Enemy> targets = new List<Enemy>();

        /// <param name="direct">탄환에 직접 맞은 적. 이미 피해를 받았다</param>
        /// <returns>폭발에 휘말린 다른 적의 수</returns>
        internal int Apply(in ShotTraits traits, Weapon weapon, Enemy direct, Vector3 point, Vector3 direction)
        {
            if (traits.Pierce > 0) Pierce(traits, weapon, direct, point, direction);
            return traits.BlastRadius > 0f ? Blast(direct, weapon, point, traits.BlastRadius) : 0;
        }

        private int Blast(Enemy direct, Weapon weapon, Vector3 center, float radius)
        {
            blastEffect.transform.position = center;
            blastEffect.transform.localScale = Vector3.one * radius;
            blastEffect.Play(true);
            sounds.PlayBlast();

            var struckCount = 0;
            FindAlive(direct);
            foreach (var enemy in targets)
            {
                var body = enemy.AttachPoint.position;
                var offset = body - center;
                if (offset.magnitude - enemy.BodyWidth * 0.5f > radius) continue;
                enemy.Health.TakeDamage(new DamageInfo(weapon.HitDamage, body, offset.normalized, 2f, shield: weapon.ShieldRule));
                struckCount++;
            }
            return struckCount;
        }

        private void Pierce(in ShotTraits traits, Weapon weapon, Enemy direct, Vector3 point, Vector3 direction)
        {
            var count = Physics.RaycastNonAlloc(point, direction, rays, pierceRange);
            System.Array.Sort(rays, 0, count, Nearest);
            struck.Clear();
            struck.Add(direct);
            var left = traits.Pierce;
            for (var i = 0; i < count && left > 0; i++)
            {
                // 적이 아닌 것(건물, 바닥)에 막히면 멈춘다.
                var part = rays[i].collider.GetComponentInParent<IDamageable>();
                if (part == null) break;
                var enemy = rays[i].collider.GetComponentInParent<Enemy>();
                if (!enemy || !part.IsAlive || !struck.Add(enemy)) continue;
                part.TakeDamage(new DamageInfo(weapon.HitDamage * traits.PartScale(part), rays[i].point, direction, shield: weapon.ShieldRule));
                if (weapon is SniperGun sniper) sniper.Poison(enemy);
                left--;
            }
        }

        private void FindAlive(Enemy except)
        {
            targets.Clear();
            foreach (var enemy in spawner.ActiveEnemies)
                if (enemy.IsAlive && enemy.State != EnemyState.Spawning && enemy != except) targets.Add(enemy);
        }
    }
}
