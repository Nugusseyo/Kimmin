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

        [Tooltip("먼지와 연기")]
        [SerializeField] internal ParticleSystem puffs;
        [Tooltip("튀는 파편")]
        [SerializeField] internal ParticleSystem sparks;
        [Tooltip("맞은 자리에서 번쩍이는 별")]
        [SerializeField] internal ParticleSystem flashes;
        [Tooltip("퍼져 나가는 고리")]
        [SerializeField] internal ParticleSystem rings;
        [SerializeField] internal ParticleSystem coins;
        [Tooltip("보스가 떨어질 자리에 커지는 그림자. 평소에는 꺼 둔다")]
        [SerializeField] internal Transform landingShadow;

        private Vector3 shadowScale;
        private float shadowTime;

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
            EnemyEvents.ProjectileShotDown -= OnProjectileShotDown;
            EnemyEvents.Attacked -= OnAttacked;
            EnemyEvents.GroundShaken -= OnGroundShaken;
            EnemyEvents.BossMoment -= OnBossMoment;
        }

        private void Update()
        {
            if (!landingShadow.gameObject.activeSelf) return;
            shadowTime += Time.deltaTime;
            landingShadow.localScale = shadowScale * Mathf.Lerp(0.2f, 1f, shadowTime / ShadowGrowTime);
            if (shadowTime > ShadowGrowTime + 1f) landingShadow.gameObject.SetActive(false);
        }

        private void OnSpawned(EnemySpawnedInfo info)
        {
            if (!info.Enemy.Data.IsBoss) Ring(6, info.Position, 1.8f, 0.7f, 0.4f);
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            var size = info.Data.IsBoss ? 3.5f : 1f;
            var center = info.Position + Vector3.up * size;
            Burst(puffs, info.Data.IsBoss ? 26 : 7, center, 2.2f * size, 0.85f * size, Smoke, 0.6f);
            Burst(coins, Mathf.Clamp(info.Gold / 5, 1, 24), center, 2.4f * size, 0.32f, Color.white, 5f);
        }

        private void OnBodyHit(BodyHitInfo info)
        {
            var color = info.Blocked ? ShieldSpark : HitSpark;
            Burst(sparks, 3, info.Position, 4f, 0.09f, color);
            Flash(flashes, info.Position, 0.5f, color);
        }

        private void OnWeakPointHit(WeakPointHitInfo info)
        {
            var color = info.Broke ? BreakSpark : WeakSpark;
            Burst(sparks, info.Broke ? 18 : 6, info.Position, info.Broke ? 10f : 6f, info.Broke ? 0.2f : 0.12f, color);
            Flash(flashes, info.Position, info.Broke ? 3.2f : 0.9f, color);
            if (info.Broke) Flash(rings, info.Position, 5f, color);
        }

        private void OnProjectileShotDown(ProjectileShotDownInfo info)
        {
            Flash(flashes, info.Position, 1.5f, ShoutColor);
            Flash(rings, info.Position, 1.9f, ShoutColor);
            Burst(sparks, 8, info.Position, 6f, 0.13f, ShoutColor);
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
                Emit(puffs, center + direction * (size * 0.5f) + Vector3.up * (size * 0.2f),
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
