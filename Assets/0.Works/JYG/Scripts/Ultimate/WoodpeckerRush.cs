using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 딱따구리 떼의 돌격 한 번. 맵의 쉴드와 열린 부위에는 한 마리씩 보내 부수고, 앞쪽의 적에게는 여러 마리를 붙여 쫀다.
    /// </summary>
    public class WoodpeckerRush
    {
        private readonly WoodpeckerRushDataSO _data;
        private readonly float _power;
        private readonly Vector3 _origin;
        private readonly Quaternion _rotation;
        private int _birdCount;

        /// <param name="power">소모한 게이지의 비율(0~1). 앞쪽의 적이 받는 피해에 곱한다</param>
        /// <param name="direction">돌격하는 방향. 위아래로 기울어 있어도 땅과 나란히 돌격한다</param>
        public WoodpeckerRush(WoodpeckerRushDataSO data, float power, Vector3 origin, Vector3 direction)
        {
            _data = data;
            _power = power;
            _origin = origin;
            _rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up));
        }

        public void Launch()
        {
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            if (spawner != null)
                foreach (Enemy enemy in spawner.ActiveEnemies)
                    if (enemy.IsAlive) SendTo(enemy);

            // 쫄 상대가 적어도 떼가 돌격하는 것이 보이게 한다.
            while (_birdCount < _data.FlockSize) SendForward();
        }

        private void SendTo(Enemy enemy)
        {
            if (enemy.Health.ShieldCurrent > 0f) SendToShield(enemy);

            foreach (EnemyWeakPoint part in enemy.WeakPoints)
                if (part.IsAlive && part.BreakRatio > 0f) SendToPart(enemy, part);

            if (!IsInFront(enemy)) return;
            for (int i = 0; i < _data.BirdsPerEnemy; i++) SendToBody(enemy, i);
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
            float damage = _data.Damage * _power / (pecks * _data.BirdsPerEnemy);

            // 같은 적에게 붙는 딱따구리끼리 겹치지 않게 가슴을 둘러싸고 앉는다. 부리 아래로 몸이 늘어지므로 가운데보다 높이 잡는다.
            float angle = (index + Random.value * 0.5f) * 360f / _data.BirdsPerEnemy;
            Vector3 offset = _rotation * Quaternion.Euler(0f, 0f, angle) * Vector3.right * 0.22f + Vector3.up * 0.25f;

            // 방패가 있으면 깨진 다음에 도착하게 한다.
            float delay = Random.Range(0f, _data.LaunchTime);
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

        private void SendForward()
        {
            Vector3 end = _origin + _rotation * new Vector3(GetRandomSide(), Random.Range(0f, 1.5f), _data.Range);
            Spawn().Fly(end, Random.Range(0f, _data.LaunchTime));
        }

        // 플레이어의 뒤쪽 여기저기에서 나타난다.
        private RushWoodpecker Spawn()
        {
            _birdCount++;
            var offset = new Vector3(GetRandomSide(), Random.Range(0f, 2f), -_data.StartDistance * Random.Range(1f, 1.5f));
            return Object.Instantiate(_data.BirdPrefab, _origin + _rotation * offset, _rotation);
        }

        private float GetRandomSide() => Random.Range(-0.5f, 0.5f) * _data.Width;

        private bool IsInFront(Enemy enemy)
        {
            Vector3 offset = Quaternion.Inverse(_rotation) * (enemy.transform.position - _origin);
            return offset.z >= 0f && offset.z <= _data.Range && Mathf.Abs(offset.x) <= _data.Width * 0.5f;
        }

        private static DamageInfo GetDamage(RushWoodpecker bird, float amount) =>
            new(amount, bird.transform.position, bird.transform.forward);

        /// <summary>방패와 약점을 뺀 몸통.</summary>
        public static Collider GetBody(Enemy enemy)
        {
            foreach (Collider collider in enemy.GetComponentsInChildren<Collider>())
                if (!collider.GetComponent<EnemyShield>() && !collider.GetComponent<EnemyWeakPoint>()) return collider;

            return null;
        }
    }
}
