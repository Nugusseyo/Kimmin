using System.Collections.Generic;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 상점에는 있지만 JYG 무기에는 아직 없는 능력(폭발, 관통, 딱따구리 쪼기)을 명중한 자리에서 대신 처리한다.
    /// 무기 쪽에 같은 기능이 생기면 이 컴포넌트만 떼면 된다.
    /// </summary>
    public sealed class ShotEffects : MonoBehaviour
    {
        private sealed class Peck
        {
            public Enemy Enemy;
            public GameObject Bird;
            public float Damage;
            public float Interval;
            public float NextTime;
            public float EndTime;
        }

        private sealed class ByDistance : IComparer<RaycastHit>
        {
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private static readonly ByDistance Nearest = new ByDistance();

        [SerializeField] private EnemySpawner spawner;
        [Tooltip("반경 1m로 만든 폭발 연출. 실제 반경만큼 키워서 재생한다")]
        [SerializeField] private ParticleSystem blastEffect;
        [Tooltip("적에게 붙어 쪼는 동안 보이는 새. 비우면 피해만 들어간다")]
        [SerializeField] private GameObject birdPrefab;
        [SerializeField] private GameSounds sounds;
        [SerializeField, Min(0)] private float pierceRange = 25f;
        [Tooltip("딱따구리가 다른 적에게 옮겨 붙을 수 있는 거리")]
        [SerializeField, Min(0)] private float chainRange = 8f;

        private readonly RaycastHit[] rays = new RaycastHit[32];
        private readonly HashSet<Enemy> struck = new HashSet<Enemy>();
        private readonly List<Enemy> targets = new List<Enemy>();
        private readonly List<Peck> pecks = new List<Peck>();

        /// <param name="direct">탄환에 직접 맞은 적. 이미 피해를 받았다</param>
        internal void Apply(in ShotTraits traits, Enemy direct, float damage, Vector3 point,
            Vector3 direction)
        {
            if (traits.BlastRadius > 0f) Blast(direct, damage, point, traits.BlastRadius);
            if (traits.Pierce > 0) Pierce(traits, direct, damage, point, direction);
            if (traits.PeckDuration > 0f) StartPecks(traits, direct, damage, point);
        }

        private void Blast(Enemy direct, float damage, Vector3 center, float radius)
        {
            blastEffect.transform.position = center;
            blastEffect.transform.localScale = Vector3.one * radius;
            blastEffect.Play(true);
            sounds.PlayBlast();

            FindAlive(direct);
            foreach (var enemy in targets)
            {
                var body = enemy.AttachPoint.position;
                var offset = body - center;
                if (offset.magnitude - enemy.BodyWidth * 0.5f > radius) continue;
                enemy.Health.TakeDamage(new DamageInfo(damage, body, offset.normalized, 2f));
            }
        }

        private void Pierce(in ShotTraits traits, Enemy direct, float damage, Vector3 point, Vector3 direction)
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
                part.TakeDamage(new DamageInfo(damage * traits.PartScale(part), rays[i].point, direction));
                left--;
            }
        }

        private void StartPecks(in ShotTraits traits, Enemy direct, float damage, Vector3 point)
        {
            StartPeck(traits, direct, damage, point);
            if (traits.PeckChain <= 0) return;

            FindAlive(direct);
            var center = direct.AttachPoint.position;
            targets.Sort((a, b) => (a.AttachPoint.position - center).sqrMagnitude
                .CompareTo((b.AttachPoint.position - center).sqrMagnitude));
            for (var i = 0; i < targets.Count && i < traits.PeckChain; i++)
            {
                var body = targets[i].AttachPoint.position;
                if ((body - center).magnitude > chainRange) break;
                StartPeck(traits, targets[i], damage, body);
            }
        }

        // 한 적에게는 한 마리만 붙는다. 다시 맞히면 시간이 늘어난다.
        private void StartPeck(in ShotTraits traits, Enemy enemy, float damage, Vector3 point)
        {
            if (!enemy.IsAlive) return;
            Peck peck = null;
            foreach (var current in pecks)
                if (current.Enemy == enemy) peck = current;
            if (peck == null)
            {
                peck = new Peck { Enemy = enemy, NextTime = Time.time + traits.PeckInterval };
                if (birdPrefab)
                {
                    peck.Bird = Instantiate(birdPrefab, point, Quaternion.LookRotation(enemy.transform.position - point),
                        enemy.AttachPoint);
                }
                pecks.Add(peck);
            }
            peck.Damage = damage;
            peck.Interval = traits.PeckInterval;
            peck.EndTime = Time.time + traits.PeckDuration;
        }

        private void Update()
        {
            for (var i = pecks.Count - 1; i >= 0; i--)
            {
                var peck = pecks[i];
                if (!peck.Enemy || !peck.Enemy.IsAlive || Time.time > peck.EndTime)
                {
                    if (peck.Bird) Destroy(peck.Bird);
                    pecks.RemoveAt(i);
                    continue;
                }
                if (Time.time < peck.NextTime) continue;
                peck.NextTime += peck.Interval;
                peck.Enemy.Health.TakeDamage(new DamageInfo(peck.Damage));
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
