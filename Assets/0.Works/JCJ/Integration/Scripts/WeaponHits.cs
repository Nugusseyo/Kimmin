using System.Collections.Generic;
using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 플레이어에 붙인다. JYG 무기의 명중을 모아 적에게 한 번만 피해를 주고 스킬 게이지를 채운다.
    /// 탄환 하나가 한 번의 물리 계산에서 여러 콜라이더에 닿을 수 있어, 가장 좋은 부위 하나만 고른다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class WeaponHits : MonoBehaviour
    {
        private struct Hit
        {
            public WeaponHitReceiver Receiver;
            public float Damage;
            /// <summary>같은 탄환인지 구별하는 용도. 처리할 때는 이미 파괴된 뒤라 참조만 비교한다. 레이저는 null.</summary>
            public object Bullet;
            public int WeaponNumber;
            public Vector3 Point;
            public Vector3 Direction;
        }

        [SerializeField] private WeaponUpgrades upgrades;
        [SerializeField] private SkillGauge gauge;
        [SerializeField] private ShotEffects shotEffects;
        [Tooltip("탄환으로 준 피해 1마다 차는 스킬 게이지")]
        [SerializeField, Min(0)] private float gaugePerDamage = 0.12f;

        private readonly List<Hit> hits = new List<Hit>();

        private void OnEnable()
        {
            EnemyEvents.Spawned += OnSpawned;
            EnemyEvents.ProjectileFired += OnProjectileFired;
        }

        private void OnDisable()
        {
            EnemyEvents.Spawned -= OnSpawned;
            EnemyEvents.ProjectileFired -= OnProjectileFired;
            hits.Clear();
        }

        private void OnSpawned(EnemySpawnedInfo info) => Attach(info.Enemy);
        private void OnProjectileFired(ProjectileFiredInfo info) => Attach(info.Projectile);

        // 풀에서 다시 나온 적에는 이미 붙어 있다.
        private void Attach(Component owner)
        {
            if (owner.GetComponentInChildren<WeaponHitReceiver>(true)) return;
            foreach (var part in owner.GetComponentsInChildren<Collider>(true))
                if (!part.TryGetComponent<WeaponHitReceiver>(out _))
                    part.gameObject.AddComponent<WeaponHitReceiver>().Bind(this, part);
        }

        // 한 번의 충돌에서 피해량(Projectile)과 탄환(WeaponBullet)이 따로 알려 오고, 어느 쪽이 먼저 올지는 정해져 있지 않다.
        internal void Report(WeaponHitReceiver receiver, float damage)
        {
            var index = FindHalf(receiver, needsDamage: true);
            var hit = index < 0 ? new Hit { Receiver = receiver } : hits[index];
            hit.Damage = damage;
            Store(index, hit);
        }

        internal void Claim(WeaponHitReceiver receiver, WeaponBullet bullet, Vector3 point)
        {
            var index = FindHalf(receiver, needsDamage: false);
            var hit = index < 0 ? new Hit { Receiver = receiver } : hits[index];
            hit.Bullet = bullet;
            hit.WeaponNumber = bullet.WeaponNumber;
            hit.Point = point;
            hit.Direction = bullet.transform.forward;
            Store(index, hit);
        }

        private int FindHalf(WeaponHitReceiver receiver, bool needsDamage)
        {
            for (var i = 0; i < hits.Count; i++)
                if (hits[i].Receiver == receiver && (needsDamage ? hits[i].Damage == 0f : hits[i].Bullet == null)) return i;
            return -1;
        }

        private void Store(int index, in Hit hit)
        {
            if (index < 0) hits.Add(hit);
            else hits[index] = hit;
        }

        private void Update()
        {
            for (var i = 0; i < hits.Count; i++)
                if (IsBestOfBullet(i)) Resolve(hits[i]);
            hits.Clear();
        }

        // 한 탄환이 여러 곳에 닿았으면 약점을, 약점이 없으면 먼저 닿은 곳을 고른다.
        private bool IsBestOfBullet(int index)
        {
            var hit = hits[index];
            if (hit.Bullet == null) return true;
            var weak = hit.Receiver.IsWeakPoint;
            for (var i = 0; i < hits.Count; i++)
            {
                if (i == index || hits[i].Bullet != hit.Bullet) continue;
                var otherWeak = hits[i].Receiver.IsWeakPoint;
                if (otherWeak && !weak || otherWeak == weak && i < index) return false;
            }
            return true;
        }

        private void Resolve(in Hit hit)
        {
            var receiver = hit.Receiver;
            if (!receiver || !receiver.IsAlive) return;
            if (hit.Bullet == null)
            {
                var origin = transform.position + Vector3.up;
                var nearest = receiver.Collider.ClosestPoint(origin);
                receiver.Deliver(hit.Damage, nearest, (nearest - origin).normalized);
                return;
            }

            var traits = upgrades.TraitsOf(hit.WeaponNumber);
            receiver.Deliver(hit.Damage * traits.PartScale(receiver), hit.Point, hit.Direction);
            gauge.Add(hit.Damage * gaugePerDamage);
            shotEffects.Apply(traits, receiver, hit.Damage, hit.Point, hit.Direction);
        }
    }
}
