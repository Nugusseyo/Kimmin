using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// EnemyEvents를 듣고 연기, 파편, 동전 같은 효과를 뿌린다. 씬에 하나만 둔다.
    /// 적마다 파티클을 두지 않고 몇 개의 시스템에 필요한 만큼만 뿌려 적이 많아도 가볍다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyEffects : MonoBehaviour
    {
        /// <summary>이보다 큰 투사체는 쏠 때와 떨어질 때 따로 크게 보이고 들린다.</summary>
        internal const float LargeProjectile = 1.3f;

        private const int GoldPerCoin = 3;
        private const int MaxCoins = 30;
        private const float GlitterInterval = 0.07f;
        private const float ShadowGrowTime = 3.8f;
        private const float GroundOffset = 0.04f;

        private static readonly Color Dust = new Color(0.93f, 0.87f, 0.76f);
        private static readonly Color Smoke = Color.white;
        private static readonly Color HitSpark = new Color(1f, 0.95f, 0.75f);
        private static readonly Color ShieldSpark = new Color(0.6f, 0.8f, 1f);
        private static readonly Color WeakSpark = new Color(1f, 0.8f, 0.2f);
        private static readonly Color BreakSpark = new Color(1f, 0.45f, 0.15f);
        private static readonly Color ShoutColor = new Color(1f, 0.4f, 0.55f);
        private static readonly Color BlasterColor = new Color(0.45f, 1f, 0.95f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        private static readonly Color PaleGold = new Color(1f, 0.92f, 0.5f);

        [Tooltip("먼지와 연기")]
        [SerializeField] internal ParticleSystem puffs;
        [Tooltip("튀는 파편")]
        [SerializeField] internal ParticleSystem sparks;
        [Tooltip("맞은 자리에서 번쩍이는 별")]
        [SerializeField] internal ParticleSystem flashes;
        [Tooltip("퍼져 나가는 고리")]
        [SerializeField] internal ParticleSystem rings;
        [SerializeField] internal ParticleSystem coins;
        [Tooltip("정예의 몸 주위에 떠오르는 금빛")]
        [SerializeField] internal ParticleSystem glitter;
        [Tooltip("보스가 떨어질 자리에 커지는 그림자. 평소에는 꺼 둔다")]
        [SerializeField] internal Transform landingShadow;

        private readonly List<Enemy> elites = new List<Enemy>();
        private Vector3 shadowScale;
        private float shadowTime;
        private float glitterTime;

        private void Awake()
        {
            shadowScale = landingShadow.localScale;
            landingShadow.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            EnemyEvents.Spawned += OnSpawned;
            EnemyEvents.Killed += OnKilled;
            EnemyEvents.BodyHit += OnBodyHit;
            EnemyEvents.WeakPointHit += OnWeakPointHit;
            EnemyEvents.ProjectileFired += OnProjectileFired;
            EnemyEvents.ProjectileShotDown += OnProjectileShotDown;
            EnemyEvents.Attacked += OnAttacked;
            EnemyEvents.GroundShaken += OnGroundShaken;
            EnemyEvents.BossMoment += OnBossMoment;
        }

        private void OnDisable()
        {
            EnemyEvents.Spawned -= OnSpawned;
            EnemyEvents.Killed -= OnKilled;
            EnemyEvents.BodyHit -= OnBodyHit;
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
            EnemyEvents.ProjectileFired -= OnProjectileFired;
            EnemyEvents.ProjectileShotDown -= OnProjectileShotDown;
            EnemyEvents.Attacked -= OnAttacked;
            EnemyEvents.GroundShaken -= OnGroundShaken;
            EnemyEvents.BossMoment -= OnBossMoment;
            elites.Clear();
        }

        private void Update()
        {
            TickElites(Time.deltaTime);
            if (!landingShadow.gameObject.activeSelf) return;
            shadowTime += Time.deltaTime;
            landingShadow.localScale = shadowScale * Mathf.Lerp(0.2f, 1f, shadowTime / ShadowGrowTime);
            if (shadowTime > ShadowGrowTime + 1f) landingShadow.gameObject.SetActive(false);
        }

        // 정예마다 파티클을 붙이지 않고 살아 있는 동안만 뿌려, 사라지면 남은 금빛도 곧 꺼진다.
        internal void TickElites(float deltaTime)
        {
            for (var i = elites.Count - 1; i >= 0; i--)
                if (!elites[i] || !elites[i].IsAlive || !elites[i].IsElite) elites.RemoveAt(i);

            glitterTime += deltaTime;
            if (glitterTime < GlitterInterval) return;
            glitterTime = 0f;
            foreach (var elite in elites) Glitter(elite);
        }

        private void Glitter(Enemy elite)
        {
            var feet = elite.transform.position;
            var angle = Random.value * Mathf.PI * 2f;
            var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (elite.BodyWidth * Random.Range(0.55f, 0.9f));
            var height = (elite.HeadPosition.y - feet.y) * Random.Range(0f, 0.8f);
            Emit(glitter, feet + side + Vector3.up * height, Vector3.up * Random.Range(0.4f, 1f), 0.6f, PaleGold);
        }

        private void OnSpawned(EnemySpawnedInfo info)
        {
            var enemy = info.Enemy;
            if (!enemy.Data.IsBoss) Ring(6, info.Position, 1.8f, 0.7f, 0.4f);
            if (!enemy.IsElite) return;
            // 풀에서 다시 나온 적은 이미 목록에 있을 수 있다.
            if (!elites.Contains(enemy)) elites.Add(enemy);
            GoldBurst(info.Position, enemy.HeadPosition, 16);
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            var boss = info.Data.IsBoss;
            var size = boss ? 3.5f : info.IsElite ? 1.5f : 1f;
            var center = info.Position + Vector3.up * size;
            Burst(puffs, boss ? 26 : info.IsElite ? 14 : 7, center, 2.2f * size, 0.85f * size, Smoke, 0.6f);
            if (info.IsElite) GoldBurst(info.Position, info.HeadPosition, 26);

            var count = Mathf.Clamp(Mathf.CeilToInt((float)info.Gold / GoldPerCoin), 1, MaxCoins);
            Burst(coins, count, info.HeadPosition, 2f + size, boss ? 0.8f : 0.36f, Color.white, 5f);
        }

        private void GoldBurst(Vector3 feet, Vector3 head, int sparkCount)
        {
            // 몸 가운데보다 조금 위에서 터뜨려야 고리와 별의 아래쪽이 땅에 잘리지 않는다.
            var center = Vector3.Lerp(feet, head, 0.65f);
            var size = (head.y - feet.y) * 1.4f;
            Flash(flashes, center, size, Gold);
            Flash(rings, center, size, Gold);
            Burst(sparks, sparkCount, center, 9f, 0.2f, Gold);
        }

        private void OnBodyHit(BodyHitInfo info)
        {
            var color = info.Blocked || info.ShieldBroken ? ShieldSpark : HitSpark;
            Burst(sparks, info.ShieldBroken ? 16 : 3, info.Position, info.ShieldBroken ? 9f : 4f,
                info.ShieldBroken ? 0.18f : 0.09f, color);
            Flash(flashes, info.Position, info.ShieldBroken ? 2.4f : 0.5f, color);
            if (info.ShieldBroken) Flash(rings, info.Position, 3.6f, color);
        }

        private void OnWeakPointHit(WeakPointHitInfo info)
        {
            var color = info.Broke ? BreakSpark : WeakSpark;
            Burst(sparks, info.Broke ? 18 : 6, info.Position, info.Broke ? 10f : 6f, info.Broke ? 0.2f : 0.12f, color);
            Flash(flashes, info.Position, info.Broke ? 3.2f : 0.9f, color);
            if (info.Broke) Flash(rings, info.Position, 5f, color);
        }

        // 보통 투사체는 쏘는 적의 외침(OnAttacked)이 발사 효과를 맡는다.
        private void OnProjectileFired(ProjectileFiredInfo info)
        {
            var muzzle = info.Projectile.transform;
            var size = muzzle.localScale.x;
            if (size < LargeProjectile) return;
            Flash(flashes, muzzle.position, 1.8f * size, ShoutColor);
            Flash(rings, muzzle.position, 2.4f * size, ShoutColor);
        }

        private void OnProjectileShotDown(ProjectileShotDownInfo info)
        {
            var size = info.Size;
            Flash(flashes, info.Position, 1.5f * size, ShoutColor);
            Flash(rings, info.Position, 1.9f * size, ShoutColor);
            Burst(sparks, Mathf.RoundToInt(8f * size), info.Position, 6f * size, 0.13f * size, ShoutColor);
            if (size >= LargeProjectile) Burst(puffs, 8, info.Position, 2f * size, 0.6f * size, Smoke);
        }

        private void OnAttacked(EnemyAttackInfo info)
        {
            switch (info.Kind)
            {
                case AttackKind.Shout: Flash(rings, info.Position, 1.6f, ShoutColor); break;
                case AttackKind.BossShout: Flash(rings, info.Position, 6f, ShoutColor); break;
                case AttackKind.Blaster: Flash(flashes, info.Position, 1f, BlasterColor); break;
            }
        }

        private void OnGroundShaken(GroundShakeInfo info)
        {
            switch (info.Kind)
            {
                case GroundShakeKind.Step:
                    Ring(9, info.Position, 3.2f, 1f, 0.6f);
                    break;
                case GroundShakeKind.Impact:
                    landingShadow.gameObject.SetActive(false);
                    Ring(26, info.Position, 13f * info.Strength, 2.6f * info.Strength, 1.8f);
                    Ring(14, info.Position, 6f * info.Strength, 3.2f * info.Strength, 3.4f);
                    break;
                case GroundShakeKind.Blast:
                    Flash(rings, info.Position, 7f, ShoutColor);
                    Flash(flashes, info.Position, 3f, ShoutColor);
                    break;
            }
        }

        private void OnBossMoment(BossMomentInfo info)
        {
            if (info.Moment != BossMoment.Incoming) return;
            shadowTime = 0f;
            landingShadow.position = info.Position + Vector3.up * GroundOffset;
            landingShadow.localScale = Vector3.zero;
            landingShadow.gameObject.SetActive(true);
        }

        private static void Flash(ParticleSystem system, Vector3 position, float size, Color color) =>
            system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = Vector3.zero,
                startSize = size,
                startColor = color,
                rotation = Random.Range(0f, 360f),
            }, 1);

        private static void Burst(ParticleSystem system, int count, Vector3 center, float speed, float size,
            Color color, float lift = 0f)
        {
            for (var i = 0; i < count; i++)
            {
                var direction = Random.onUnitSphere;
                Emit(system, center + direction * (size * 0.3f),
                    direction * (speed * Random.Range(0.4f, 1f)) + Vector3.up * lift, size, color);
            }
        }

        // 땅을 따라 사방으로 밀려나는 먼지.
        private void Ring(int count, Vector3 center, float speed, float size, float lift)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = (i + Random.value) / count * Mathf.PI * 2f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Emit(puffs, center + direction * (size * 0.5f) + Vector3.up * (size * 0.4f),
                    direction * (speed * Random.Range(0.6f, 1.1f)) + Vector3.up * (lift * Random.value), size, Dust);
            }
        }

        private static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, Color color) =>
            system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size * Random.Range(0.65f, 1.15f),
                startColor = color,
                rotation = Random.Range(0f, 360f),
            }, 1);
    }
}
