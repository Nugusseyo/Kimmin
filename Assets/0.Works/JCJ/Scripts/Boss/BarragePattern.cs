using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>가로로 늘어선 투사체를 여러 번 발사한다. 모두 격추할 수 있다.</summary>
    public sealed class BarragePattern : BossPattern
    {
        [SerializeField] internal EnemyProjectile projectilePrefab;
        [SerializeField] internal Transform muzzle;
        [SerializeField, Min(1)] private int waves = 3;
        [SerializeField, Min(1)] private int shotsPerWave = 5;
        [SerializeField, Min(0)] private float shotSpacing = 1.4f;
        [SerializeField, Min(0.1f)] private float waveInterval = 0.8f;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 8f;
        [SerializeField, Min(0)] private float damageScale = 0.5f;

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            await Telegraph(context, context.Data.TelegraphTime / speed, token);
            for (var wave = 0; wave < waves; wave++)
            {
                context.View.PlayAttack();
                for (var shot = 0; shot < shotsPerWave; shot++)
                {
                    var offset = (shot - (shotsPerWave - 1) * 0.5f) * shotSpacing;
                    context.Projectiles.Fire(projectilePrefab, muzzle.position + transform.right * offset,
                        context.TargetPoint, context.Target, projectileSpeed, context.Damage * damageScale);
                }
                await Wait(waveInterval / speed, token);
            }
            return true;
        }
    }
}
