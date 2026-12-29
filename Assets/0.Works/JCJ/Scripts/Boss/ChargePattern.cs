using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ
{
    /// <summary>모으는 동안 약점을 연다. 모두 부수면 공격이 취소되고, 실패하면 거대한 소리 파동이 날아간다.</summary>
    public sealed class ChargePattern : BossPattern
    {
        private const float WaveTime = 0.4f;
        private const float ChargedScale = 0.3f;

        [SerializeField] internal EnemyWeakPoint[] weakPoints = Array.Empty<EnemyWeakPoint>();
        [SerializeField] internal Transform muzzle;
        [Tooltip("총구에서 부풀다가 플레이어에게 날아가는 파동. 평소에는 꺼 둔다. 비우면 바로 피해를 준다")]
        [SerializeField] internal Transform shockwave;
        [SerializeField, Min(0.5f)] private float chargeTime = 5f;
        [SerializeField, Min(0)] private float damageScale = 6f;

        private Vector3 waveScale;

        private void Awake()
        {
            if (!shockwave) return;
            waveScale = shockwave.localScale;
            shockwave.gameObject.SetActive(false);
        }

        public override async UniTask<bool> ExecuteAsync(AttackContext context, float speed, CancellationToken token)
        {
            EnemyEvents.RaiseBossMoment(new BossMomentInfo(BossMoment.ChargeStarted, transform.position, context.Data));
            if (!await ChargeAsync(context, chargeTime / speed, token))
            {
                EnemyEvents.RaiseBossMoment(
                    new BossMomentInfo(BossMoment.ChargeStopped, transform.position, context.Data));
                return false;
            }

            context.View.PlayAttack();
            if (shockwave) await FlyAsync(context.View.AttackLead, context.TargetPoint, token);
            else await Wait(context.View.AttackLead, token);
            if (!context.TargetPoint || !context.Target.IsAlive) return true;

            var point = context.TargetPoint.position;
            context.Target.TakeDamage(
                new DamageInfo(context.Damage * damageScale, point, (point - transform.position).normalized));
            EnemyEvents.RaiseGroundShaken(new GroundShakeInfo(GroundShakeKind.Blast, point, 1f));
            return true;
        }

        /// <returns>끝까지 모았으면 true, 약점이 모두 부서졌으면 false</returns>
        private async UniTask<bool> ChargeAsync(AttackContext context, float seconds, CancellationToken token)
        {
            foreach (var weakPoint in weakPoints)
                if (weakPoint) weakPoint.Open();
            context.View.BeginTelegraph(seconds, telegraphColor);
            context.View.BeginCharge();
            Warning = "";
            try
            {
                for (var remaining = seconds; remaining > 0f; remaining -= Time.deltaTime)
                {
                    CastRatio = remaining / seconds;
                    if (AllBroken()) return false;
                    ShowWave(Origin, context.TargetPoint, ChargedScale * (1f - CastRatio));
                    await UniTask.Yield(PlayerLoopTiming.Update, token, true);
                }
                return !AllBroken();
            }
            finally
            {
                CastRatio = 0f;
                HideWave();
                context.View.EndCharge();
                context.View.EndTelegraph();
                foreach (var weakPoint in weakPoints)
                    if (weakPoint) weakPoint.SetExposed(false);
            }
        }

        private async UniTask FlyAsync(float lead, Transform targetPoint, CancellationToken token)
        {
            try
            {
                for (var time = -lead; time < WaveTime && targetPoint; time += Time.deltaTime)
                {
                    var ratio = Mathf.Clamp01(time / WaveTime);
                    ShowWave(Vector3.Lerp(Origin, targetPoint.position, ratio), targetPoint,
                        Mathf.Lerp(ChargedScale, 1f, ratio));
                    await UniTask.Yield(PlayerLoopTiming.Update, token, true);
                }
            }
            finally
            {
                HideWave();
            }
        }

        private Vector3 Origin => muzzle ? muzzle.position : transform.position;

        private void ShowWave(Vector3 position, Transform targetPoint, float scale)
        {
            if (!shockwave || !targetPoint) return;
            shockwave.gameObject.SetActive(true);
            shockwave.position = position;
            var direction = targetPoint.position - position;
            if (direction.sqrMagnitude > 0.0001f) shockwave.rotation = Quaternion.LookRotation(direction);
            shockwave.localScale = waveScale * scale;
        }

        private void HideWave()
        {
            if (shockwave) shockwave.gameObject.SetActive(false);
        }

        // 에디터에서 지운 약점이 목록에 빈 칸으로 남아도 패턴이 멈추지 않게 건너뛴다.
        private bool AllBroken()
        {
            var broken = false;
            foreach (var weakPoint in weakPoints)
            {
                if (!weakPoint) continue;
                if (!weakPoint.IsBroken) return false;
                broken = true;
            }
            return broken;
        }
    }
}
