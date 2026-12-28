using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>부채꼴로 퍼졌다가 플레이어에게 모이는 투사체를 여러 번 발사한다. 모두 격추할 수 있다.</summary>
    public sealed class BarragePattern : BossPattern
    {
        [SerializeField] internal EnemyProjectile projectilePrefab;
        [SerializeField] internal Transform muzzle;
        [SerializeField, Min(1)] private int waves = 3;
        [SerializeField, Min(1)] private int shotsPerWave = 5;
        [Tooltip("가장 넓게 벌어졌을 때 투사체 사이의 간격")]
        [SerializeField, Min(0)] private float shotSpacing = 2f;
        [SerializeField, Min(0.1f)] private float waveInterval = 0.8f;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 8f;
        [SerializeField, Min(0)] private float damageScale = 0.5f;

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            await Telegraph(context, context.Data.TelegraphTime / speed, token);
            for (var wave = 0; wave < waves; wave++)
            {
                context.View.PlayAttack();
                await Wait(context.View.AttackLead, token);
                for (var shot = 0; shot < shotsPerWave; shot++)
                {
                    var side = shot - (shotsPerWave - 1) * 0.5f;
                    // 짝수 번째 물결은 위로 들려, 한 줄을 훑는 것만으로 모두 맞지 않게 한다.
                    var lift = wave % 2 == 0 ? 0f : shotSpacing;
                    context.Projectiles.Fire(projectilePrefab, muzzle.position, context.TargetPoint, context.Target,
                        projectileSpeed, context.Damage * damageScale,
                        transform.right * (side * shotSpacing) + Vector3.up * lift);
                }
                await Wait(waveInterval / speed, token);
            }
            return true;
        }
    }
}
