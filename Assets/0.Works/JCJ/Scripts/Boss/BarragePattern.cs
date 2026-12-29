using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 부채꼴로 퍼졌다가 플레이어에게 모이는 투사체를 여러 번 발사한다. 모두 격추할 수 있다.
    /// 큰 투사체를 넣으면 첫 물결과 함께 하나를 쏜다.
    /// 약점을 넣으면 쏘기 전에 숨을 모으고, 그동안 약점을 모두 부수면 쏘지 못한다.
    /// </summary>
    public sealed class BarragePattern : WeakPointPattern
    {
        private const int Shapes = 4;

        [SerializeField] internal EnemyProjectile projectilePrefab;
        [SerializeField] internal Transform muzzle;
        [SerializeField, Min(1)] private int waves = 3;
        [SerializeField, Min(1)] private int shotsPerWave = 5;
        [Tooltip("가장 넓게 벌어졌을 때 투사체 사이의 간격")]
        [SerializeField, Min(0)] private float shotSpacing = 2f;
        [SerializeField, Min(0.1f)] private float waveInterval = 0.8f;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 8f;
        [SerializeField, Min(0)] private float damageScale = 0.5f;
        [Tooltip("큰 고함처럼 경고 문구를 더 굵고 크게 보여준다")]
        [SerializeField] internal bool loud;
        [Header("함께 쏘는 큰 투사체. 비우면 쏘지 않는다")]
        [SerializeField] internal EnemyProjectile heavyPrefab;
        [SerializeField, Min(0.1f)] private float heavySpeed = 5f;
        [SerializeField, Min(0)] private float heavyDamageScale = 2.5f;

        [Header("Weak Points를 넣었을 때만 쓴다")]
        [Tooltip("약점을 열고 모으는 시간. 예고 시간도 여기에 들어간다")]
        [SerializeField, Min(0.5f)] private float chargeTime = 5f;

        private int shape;

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            if (weakPoints.Length == 0) await Telegraph(context, context.Data.TelegraphTime / speed, token);
            else if (!await ChargeAsync(context, speed, token)) return false;

            for (var wave = 0; wave < waves; wave++)
            {
                context.View.PlayAttack();
                await Wait(context.View.AttackLead, token);
                if (wave == 0 && heavyPrefab) Fire(context, heavyPrefab, heavySpeed, heavyDamageScale, Vector3.zero);
                FireRow(context);
                await Wait(waveInterval / speed, token);
            }
            return true;
        }

        /// <returns>끝까지 모았으면 true, 약점이 모두 부서졌으면 false</returns>
        private async UniTask<bool> ChargeAsync(AttackContext context, float speed, CancellationToken token)
        {
            var seconds = chargeTime / speed;
            var warningTime = context.Data.TelegraphTime / speed;
            EnemyEvents.RaiseBossMoment(new BossMomentInfo(BossMoment.ChargeStarted, transform.position, context.Data));
            OpenWeakPoints();
            context.View.BeginTelegraph(seconds, telegraphColor);
            context.View.BeginCharge();
            try
            {
                for (var remaining = seconds; remaining > 0f && !AllBroken(); remaining -= Time.deltaTime)
                {
                    CastRatio = remaining / seconds;
                    // 문구는 쏘기 직전에만 띄워, 모으는 중인지 곧 날아오는지 구분되게 한다.
                    if (remaining <= warningTime) Warning = warning;
                    await UniTask.Yield(PlayerLoopTiming.Update, token, true);
                }
            }
            finally
            {
                CastRatio = 0f;
                Warning = "";
                context.View.EndCharge();
                context.View.EndTelegraph();
                CloseWeakPoints();
            }

            if (!AllBroken()) return true;
            EnemyEvents.RaiseBossMoment(new BossMomentInfo(BossMoment.ChargeStopped, transform.position, context.Data));
            return false;
        }

        private void FireRow(in AttackContext context)
        {
            for (var shot = 0; shot < shotsPerWave; shot++)
            {
                var side = (shot - (shotsPerWave - 1) * 0.5f) * shotSpacing;
                var height = Lift(shot / Mathf.Max(1f, shotsPerWave - 1f)) * shotSpacing;
                Fire(context, projectilePrefab, projectileSpeed, damageScale,
                    transform.right * side + Vector3.up * height);
            }
            // 다음에 이 패턴을 쓸 때도 이어서 바뀌게 해, 매번 같은 순서로 보이지 않게 한다.
            shape = (shape + 1) % Shapes;
        }

        /// <summary>물결마다 가로줄, 한쪽이 들린 줄, V자, 반대쪽이 들린 줄로 바뀐다.</summary>
        /// <param name="along">줄의 한쪽 끝에서 다른 쪽 끝까지(0~1)</param>
        private float Lift(float along) => shape switch
        {
            1 => along,
            2 => Mathf.Abs(2f * along - 1f),
            3 => 1f - along,
            _ => 0f,
        };

        private void Fire(in AttackContext context, EnemyProjectile prefab, float speed, float scale, Vector3 bend) =>
            context.Projectiles.Fire(prefab, muzzle.position, context.TargetPoint, context.Target, speed,
                context.Damage * scale, bend, context.Attacker);
    }
}
