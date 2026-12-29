using System.Collections.Generic;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 적에게 붙어 일정 간격으로 피해를 주는 독. 적 하나에 하나만 붙고, 맞을 때마다 독이 안에 쌓인다.
    /// 쌓인 독은 저마다 따로 시간이 흐르고, 피해는 쉴드를 다루는 방식이 같은 것끼리 합쳐서 한 번에 준다.
    /// </summary>
    public class PoisonEffect : MonoBehaviour
    {
        private const float TickInterval = 0.5f;
        // 소수점 오차로 남은 아주 짧은 시간이 피해를 한 번 더 주지 않게 한다.
        private const float MinRemainingTime = 0.001f;

        private struct Dose
        {
            public float DamagePerSecond;
            public float RemainingTime;
            public ShieldRule ShieldRule;
            // 독을 걸고 있는 것. 한 번 맞고 끝나는 독은 비어 있다.
            public Object Source;
        }

        private static readonly Dictionary<Enemy, PoisonEffect> Active = new();

        [SerializeField] private ParticleSystem bubbles;
        [Tooltip("독 하나마다 1초에 나오는 방울 수. 많이 쌓일수록 방울이 많아진다")]
        [SerializeField, Min(0f)] private float bubblesPerDose = 8f;

        private readonly List<Dose> _doses = new();
        // ShieldRule마다 따로 모은다.
        private readonly float[] _pendingDamage = new float[System.Enum.GetValues(typeof(ShieldRule)).Length];
        private Enemy _enemy;
        private float _untilTick = TickInterval;

        /// <summary>지금 쌓여 있는 독의 수.</summary>
        public int DoseCount => _doses.Count;

        /// <summary>적에게 독을 하나 더한다. 이미 독에 걸린 적이면 그 위에 쌓는다.</summary>
        public static void Apply(PoisonEffect prefab, Enemy enemy, float damagePerSecond, float duration, ShieldRule shieldRule = ShieldRule.Absorb)
        {
            Add(prefab, enemy, null, damagePerSecond, duration, shieldRule);
        }

        /// <summary>source가 이미 건 독이 있으면 남은 시간만 duration으로 되돌리고, 없으면 새로 하나 쌓는다.</summary>
        public static void Renew(PoisonEffect prefab, Enemy enemy, Object source, float damagePerSecond, float duration, ShieldRule shieldRule = ShieldRule.Absorb)
        {
            if (Active.TryGetValue(enemy, out PoisonEffect effect) && effect.TryRenew(source, duration)) return;

            Add(prefab, enemy, source, damagePerSecond, duration, shieldRule);
        }

        /// <summary>source가 건 독이 이미 있으면 그대로 두고, 없을 때만 하나 쌓는다.</summary>
        public static void ApplyOnce(PoisonEffect prefab, Enemy enemy, Object source, float damagePerSecond, float duration, ShieldRule shieldRule = ShieldRule.Absorb)
        {
            if (Active.TryGetValue(enemy, out PoisonEffect effect) && effect._doses.Exists(dose => dose.Source == source)) return;

            Add(prefab, enemy, source, damagePerSecond, duration, shieldRule);
        }

        private static void Add(PoisonEffect prefab, Enemy enemy, Object source, float damagePerSecond, float duration, ShieldRule shieldRule)
        {
            if (damagePerSecond <= 0f || duration <= 0f) return;

            if (!Active.TryGetValue(enemy, out PoisonEffect effect))
            {
                effect = Instantiate(prefab, enemy.AttachPoint.position, prefab.transform.rotation);
                effect.Attach(enemy);
            }

            effect._doses.Add(new Dose { DamagePerSecond = damagePerSecond, RemainingTime = duration, ShieldRule = shieldRule, Source = source });
            effect.UpdateBubbles();
        }

        private bool TryRenew(Object source, float duration)
        {
            for (int i = 0; i < _doses.Count; i++)
            {
                Dose dose = _doses[i];
                if (dose.Source != source) continue;

                dose.RemainingTime = duration;
                _doses[i] = dose;
                return true;
            }

            return false;
        }

        private void Attach(Enemy enemy)
        {
            _enemy = enemy;
            _enemy.Despawned += HandleDespawned;
            Active.Add(enemy, this);

            ParticleSystem.ShapeModule shape = bubbles.shape;
            shape.radius = enemy.BodyWidth * 0.5f;
        }

        private void Update()
        {
            if (!_enemy.IsAlive)
            {
                Finish();
                return;
            }

            PassTime(Time.deltaTime);

            _untilTick -= Time.deltaTime;
            if (_untilTick > 0f && _doses.Count > 0) return;

            _untilTick += TickInterval;
            DealPendingDamage();
            if (_doses.Count == 0) Finish();
        }

        private void LateUpdate()
        {
            transform.position = _enemy.AttachPoint.position;
        }

        private void OnDestroy()
        {
            Detach();
        }

        private void PassTime(float deltaTime)
        {
            int count = _doses.Count;
            for (int i = count - 1; i >= 0; i--)
            {
                Dose dose = _doses[i];
                _pendingDamage[(int)dose.ShieldRule] += dose.DamagePerSecond * Mathf.Min(deltaTime, dose.RemainingTime);
                dose.RemainingTime -= deltaTime;

                if (dose.RemainingTime > MinRemainingTime) _doses[i] = dose;
                else _doses.RemoveAt(i);
            }

            if (_doses.Count != count) UpdateBubbles();
        }

        private void DealPendingDamage()
        {
            // 앞의 피해로 적이 쓰러지면 바로 떨어지므로, 남은 피해는 줄 곳이 없다.
            for (int i = 0; i < _pendingDamage.Length && _enemy != null; i++)
            {
                float damage = _pendingDamage[i];
                _pendingDamage[i] = 0f;
                _enemy.Health.TakeDamage(new DamageInfo(damage, _enemy.AttachPoint.position, shield: (ShieldRule)i));
            }
        }

        private void UpdateBubbles()
        {
            ParticleSystem.EmissionModule emission = bubbles.emission;
            emission.rateOverTime = bubblesPerDose * _doses.Count;
        }

        /// <summary>적에게서 떨어지고, 이미 나온 방울이 다 사라지면 없어진다.</summary>
        private void Finish()
        {
            if (!enabled) return;

            enabled = false;
            Detach();
            bubbles.Stop();
            Destroy(gameObject, bubbles.main.startLifetime.constantMax);
        }

        private void Detach()
        {
            if (_enemy == null) return;

            _enemy.Despawned -= HandleDespawned;
            Active.Remove(_enemy);
            _enemy = null;
        }

        // 적은 풀에서 다시 쓰이므로, 사라지는 순간에 떨어지지 않으면 다음에 나타난 적이 독에 걸려 있다.
        private void HandleDespawned(Enemy enemy)
        {
            Finish();
        }
    }
}
