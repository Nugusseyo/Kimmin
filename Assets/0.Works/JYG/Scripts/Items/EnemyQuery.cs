using System;
using System.Collections.Generic;
using JCJ;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JYG.Items
{
    /// <summary>아이템과 궁극기가 맞힐 적을 찾는다. 나타나는 중인 적은 아직 맞지 않으므로 뺀다.</summary>
    public static class EnemyQuery
    {
        private static EnemySpawner _spawner;

        private static EnemySpawner Spawner =>
            _spawner != null ? _spawner : _spawner = Object.FindAnyObjectByType<EnemySpawner>();

        /// <summary>지금 웨이브의 적 체력 배율. 뒤 웨이브에서도 아이템이 같은 몫을 하도록 피해에 곱한다.</summary>
        public static float WaveHealth => Spawner != null ? Spawner.Difficulty.Health : 1f;

        /// <summary>조건에 맞는 적을 모두 찾는다. 맞은 보스가 쫄을 부르면 스포너의 목록이 바뀌므로 새 목록에 담아 준다.</summary>
        public static List<Enemy> FindAll(Predicate<Enemy> condition)
        {
            var enemies = new List<Enemy>();
            if (Spawner == null) return enemies;

            foreach (Enemy enemy in Spawner.ActiveEnemies)
                if (IsHittable(enemy) && condition(enemy)) enemies.Add(enemy);

            return enemies;
        }

        public static List<Enemy> FindWithin(Vector3 point, float radius) =>
            FindAll(enemy => GetDistance(enemy, point) <= radius);

        /// <summary>조건에 맞는 적을 point에서 가까운 순서로 count마리까지 찾는다.</summary>
        public static List<Enemy> FindNearest(Vector3 point, int count, Predicate<Enemy> condition)
        {
            List<Enemy> enemies = FindAll(condition);
            enemies.Sort((a, b) => GetDistance(a, point).CompareTo(GetDistance(b, point)));
            if (enemies.Count > count) enemies.RemoveRange(count, enemies.Count - count);
            return enemies;
        }

        public static bool AnyWithin(Vector3 point, float radius)
        {
            if (Spawner == null) return false;

            foreach (Enemy enemy in Spawner.ActiveEnemies)
                if (IsHittable(enemy) && GetDistance(enemy, point) <= radius) return true;

            return false;
        }

        /// <summary>point에서 range 안에 있는, 가장 가까운 적 투사체. 없으면 null.</summary>
        public static EnemyProjectile FindNearestProjectile(Vector3 point, float range)
        {
            if (Spawner == null) return null;

            EnemyProjectile nearest = null;
            float nearestDistance = range;
            foreach (EnemyProjectile projectile in Spawner.ActiveProjectiles)
            {
                float distance = Vector3.Distance(projectile.transform.position, point);
                if (!projectile.IsAlive || distance > nearestDistance) continue;

                nearest = projectile;
                nearestDistance = distance;
            }

            return nearest;
        }

        /// <summary>point에서 적의 몸까지의 거리. 몸을 발끝에서 머리까지 세운 기둥으로 보며, 안에 있으면 0이다.</summary>
        private static float GetDistance(Enemy enemy, Vector3 point)
        {
            Vector3 center = enemy.transform.position;
            center.y = Mathf.Clamp(point.y, center.y, enemy.HeadPosition.y);
            return Mathf.Max(0f, Vector3.Distance(point, center) - enemy.BodyWidth * 0.5f);
        }

        private static bool IsHittable(Enemy enemy) => enemy.IsAlive && enemy.State != EnemyState.Spawning;
    }
}
