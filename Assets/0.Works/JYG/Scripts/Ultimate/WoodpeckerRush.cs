using System.Collections.Generic;
using JCJ;
using JYG.Items;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 딱따구리 떼의 돌격 한 번. 맵의 쉴드와 열린 부위에는 한 마리씩 보내 부수고, 앞쪽의 적에게는 여러 마리를 붙여 쫀다.
    /// </summary>
    public class WoodpeckerRush
    {
        private readonly WoodpeckerRushDataSO _data;
        private readonly Weapon _weapon;
        private readonly UltimatePerks _perks;
        private readonly float _power;
        private readonly float _damage;
        private readonly float _range;
        private readonly float _width;
        private readonly int _birdsPerEnemy;
        private readonly float _launchTime;
        private readonly Vector3 _origin;
        private readonly Quaternion _rotation;
        private int _birdCount;

        /// <param name="power">소모한 게이지의 비율(0~1)</param>
        /// <param name="direction">돌격하는 방향. 위아래로 기울어 있어도 땅과 나란히 돌격한다</param>
        public WoodpeckerRush(WoodpeckerRushDataSO data, Weapon weapon, float power, Vector3 origin, Vector3 direction)
        {
            _data = data;
            _weapon = weapon;
            _perks = weapon.Perks;
            _power = power;

            bool isStorm = _perks.Has(UltimatePerk.BirdStorm);
            _damage = weapon.Damage * data.DamageMultiplier * power * (1f + data.DamagePerStage * _perks.Stage)
                * (isStorm ? data.StormDamage : 1f);
            _range = data.Range + data.ReachPerStage.x * _perks.Stage;
            _width = data.Width + data.ReachPerStage.y * _perks.Stage;
            _birdsPerEnemy = data.BirdsPerEnemy + data.BirdsPerStage * _perks.Stage;
            _launchTime = isStorm ? data.StormTime : data.LaunchTime;
            _origin = origin;
            _rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up));
        }

        public void Launch()
        {
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            if (spawner != null)
                foreach (Enemy enemy in spawner.ActiveEnemies)
                    if (enemy.IsAlive) SendTo(enemy);

            if (_perks.Has(UltimatePerk.ChiefBird)) SendChief();
            if (_perks.Has(UltimatePerk.ClingingBirds)) SendClinging();

            // 쫄 상대가 적어도 떼가 돌격하는 것이 보이게 한다.
            while (_birdCount < _data.FlockSize + _data.FlockPerStage * _perks.Stage) SendForward();
        }

        private void SendTo(Enemy enemy)
        {
            if (enemy.Health.ShieldCurrent > 0f) SendToShield(enemy);

            foreach (EnemyWeakPoint part in enemy.WeakPoints)
                if (part.IsAlive && part.BreakRatio > 0f) SendToPart(enemy, part);

            if (!IsInFront(enemy)) return;
            for (int i = 0; i < _birdsPerEnemy; i++) SendToBody(enemy, i);
        }

        private void SendToShield(Enemy enemy)
        {
            var shield = enemy.GetComponentInChildren<EnemyShield>();
            Collider target = shield != null ? shield.GetComponent<Collider>() : GetBody(enemy);
            EnemyHealth health = enemy.Health;
            RushWoodpecker bird = Spawn();
            int pecks = _data.ShieldPecks;

            bird.Attack(enemy, target, target.transform.position, 0f, _data.PeckRate, () =>
            {
                // 남은 쉴드를 남은 횟수로 나눠 깎아서, 마지막에 쪼는 순간 깨지게 한다.
                health.TakeDamage(GetDamage(bird, health.ShieldCurrent / pecks));
                pecks = Mathf.Max(1, pecks - 1);
                return health.IsAlive && health.ShieldCurrent > 0f;
            });
        }

        private void SendToPart(Enemy enemy, EnemyWeakPoint part)
        {
            RushWoodpecker bird = Spawn();
            // 부위의 내구도는 적의 체력 배율만큼 늘어난다. 피해도 함께 키워야 언제나 같은 횟수에 부서진다.
            float damage = _data.PartDamage * enemy.Health.Max / enemy.Data.MaxHealth;

            bird.Attack(enemy, part.GetComponent<Collider>(), part.transform.position, 0f, _data.PeckRate, () =>
            {
                part.TakeDamage(GetDamage(bird, damage));
                return part.IsAlive;
            });
        }

        private void SendToBody(Enemy enemy, int index)
        {
            EnemyHealth health = enemy.Health;
            RushWoodpecker bird = Spawn();
            int pecks = Mathf.Max(1, Mathf.RoundToInt(_data.PeckTime * _data.PeckRate));
            float damage = _damage / (pecks * _birdsPerEnemy);

            // 같은 적에게 붙는 딱따구리끼리 겹치지 않게 가슴을 둘러싸고 앉는다. 부리 아래로 몸이 늘어지므로 가운데보다 높이 잡는다.
            float angle = (index + Random.value * 0.5f) * 360f / _birdsPerEnemy;
            Vector3 offset = _rotation * Quaternion.Euler(0f, 0f, angle) * Vector3.right * 0.22f + Vector3.up * 0.25f;

            // 방패가 있으면 깨진 다음에 도착하게 한다.
            float delay = Random.Range(0f, _launchTime);
            if (health.ShieldCurrent > 0f) delay += _data.LaunchTime;

            bird.Attack(enemy, GetBody(enemy), enemy.AttachPoint.position + offset * enemy.BodyWidth, delay, _data.PeckRate, () =>
            {
                // 방패보다 먼저 도착했으면 피해가 쉴드에 막히지 않게, 깨질 때까지는 쪼는 시늉만 한다.
                if (health.ShieldCurrent > 0f) return true;

                health.TakeDamage(GetDamage(bird, damage));
                pecks--;
                return health.IsAlive && pecks > 0;
            });
        }

        /// <summary>적이 가장 많이 모인 곳에 박치기해 터진다. 보스가 있으면 보스에게 간다.</summary>
        private void SendChief()
        {
            Enemy target = null;
            int most = -1;
            foreach (Enemy enemy in EnemyQuery.FindAll(IsReachable))
            {
                int crowd = enemy.Data.IsBoss ? int.MaxValue
                    : EnemyQuery.FindWithin(enemy.AttachPoint.position, _data.ChiefRadius).Count;
                if (crowd <= most) continue;
                most = crowd;
                target = enemy;
            }

            if (target == null) return;
            RushWoodpecker chief = Spawn();
            chief.transform.localScale *= _data.ChiefScale;
            // 떼가 방패를 깬 다음에 도착하게 한다.
            chief.Attack(target, GetBody(target), target.AttachPoint.position, _launchTime + _data.LaunchTime, _data.PeckRate, () =>
            {
                Explode(chief.transform.position);
                return false;
            });
        }

        private void Explode(Vector3 center)
        {
            Object.Instantiate(_data.ChiefExplosion, center, Quaternion.identity).transform.localScale = Vector3.one * _data.ChiefRadius;
            foreach (Enemy enemy in EnemyQuery.FindWithin(center, _data.ChiefRadius))
            {
                float percent = enemy.Data.IsBoss ? _data.ChiefBossPercent : _data.ChiefPercent;
                Vector3 point = enemy.AttachPoint.position;
                enemy.Health.TakeDamage(new DamageInfo(enemy.Health.Max * percent * 0.01f * _power, point, point - center,
                    shield: ShieldRule.Corrode));
            }
        }

        /// <summary>떼가 다 쪼고 떠난 뒤에도 한 마리씩 남아, 평소에 쏜 딱따구리처럼 쫀다.</summary>
        private void SendClinging()
        {
            List<Enemy> targets = EnemyQuery.FindNearest(_origin, int.MaxValue, IsReachable);
            targets.Sort((a, b) => b.Data.IsBoss.CompareTo(a.Data.IsBoss));
            for (int i = 0; i < Mathf.Min(_data.ClingTargets, targets.Count); i++)
            {
                EnemyHealth health = targets[i].Health;
                RushWoodpecker bird = Spawn();
                float damage = _weapon.Damage;
                int pecks = _weapon.PeckCount;
                bird.Attack(targets[i], GetBody(targets[i]), targets[i].AttachPoint.position, _launchTime + _data.PeckTime, _weapon.PeckRate, () =>
                {
                    health.TakeDamage(new DamageInfo(damage, bird.transform.position, bird.transform.forward, shield: ShieldRule.Break));
                    pecks--;
                    return health.IsAlive && pecks > 0;
                });
            }
        }

        private void SendForward()
        {
            Vector3 end = _origin + _rotation * new Vector3(GetRandomSide(), Random.Range(0f, 1.5f), _range);
            Spawn().Fly(end, Random.Range(0f, _launchTime));
        }

        // 플레이어의 뒤쪽 여기저기에서 나타난다.
        private RushWoodpecker Spawn()
        {
            _birdCount++;
            var offset = new Vector3(GetRandomSide(), Random.Range(0f, 2f), -_data.StartDistance * Random.Range(1f, 1.5f));
            RushWoodpecker bird = Object.Instantiate(_data.BirdPrefab, _origin + _rotation * offset, _rotation);
            if (_perks.Has(UltimatePerk.FastBirds)) bird.SpeedRatio = _data.FastSpeed;
            return bird;
        }

        private float GetRandomSide() => Random.Range(-0.5f, 0.5f) * _width;

        // 보스는 떼가 돌격하는 거리보다 멀리 서 있으므로, 보스를 먼저 노리는 새는 어디까지든 날아간다.
        private bool IsReachable(Enemy enemy) => enemy.Data.IsBoss || IsInFront(enemy);

        private bool IsInFront(Enemy enemy)
        {
            Vector3 offset = Quaternion.Inverse(_rotation) * (enemy.transform.position - _origin);
            return offset.z >= 0f && offset.z <= _range && Mathf.Abs(offset.x) <= _width * 0.5f;
        }

        // 쉴드를 정해진 횟수에 깨야 하므로, 쉴드에 막혀 줄어들지 않는 피해로 준다.
        private static DamageInfo GetDamage(RushWoodpecker bird, float amount) =>
            new(amount, bird.transform.position, bird.transform.forward, shield: ShieldRule.Corrode);

        /// <summary>방패와 약점을 뺀 몸통.</summary>
        public static Collider GetBody(Enemy enemy)
        {
            foreach (Collider collider in enemy.GetComponentsInChildren<Collider>())
                if (!collider.GetComponent<EnemyShield>() && !collider.GetComponent<EnemyWeakPoint>()) return collider;

            return null;
        }
    }
}
