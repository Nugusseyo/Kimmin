using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>게이지를 모두 소모해 조준 방향으로 레이저를 짧게 발사한다. 데미지는 소모한 게이지에 비례한다.</summary>
    [RequireComponent(typeof(SkillGauge))]
    public class LaserSkill : MonoBehaviour
    {
        [Tooltip("레이저가 시작되는 위치와 방향")]
        [SerializeField] private Transform origin;
        [SerializeField] private LineRenderer beam;

        [Tooltip("게이지가 가득 찼을 때의 데미지")]
        [SerializeField, Min(0f)] private float maxDamage = 20f;
        [SerializeField, Min(0f)] private float range = 60f;
        [Tooltip("레이저가 보이는 시간. 데미지는 발사 순간 한 번만 들어간다")]
        [SerializeField, Min(0f)] private float beamDuration = 0.2f;
        [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;

        private SkillGauge _gauge;
        private CancellationTokenSource _beamCts;

        private void Awake()
        {
            _gauge = GetComponent<SkillGauge>();
            beam.enabled = false;
        }

        private void OnDisable()
        {
            HideBeam();
        }

        public void Execute()
        {
            if (_gauge.Current <= 0f) return;

            float damage = maxDamage * _gauge.ConsumeAll();
            Vector3 end = origin.position + origin.forward * range;

            if (Physics.Raycast(origin.position, origin.forward, out RaycastHit hit, range, hitLayers, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(new DamageInfo(damage, hit.point, origin.forward));
            }

            HideBeam();
            _beamCts = new CancellationTokenSource();
            ShowBeamAsync(origin.position, end, _beamCts.Token).Forget();
        }

        private async UniTaskVoid ShowBeamAsync(Vector3 start, Vector3 end, CancellationToken token)
        {
            beam.SetPosition(0, start);
            beam.SetPosition(1, end);
            beam.enabled = true;

            bool isCanceled = await UniTask.WaitForSeconds(beamDuration, cancellationToken: token)
                .SuppressCancellationThrow();
            if (isCanceled) return;

            HideBeam();
        }

        private void HideBeam()
        {
            if (beam != null) beam.enabled = false;

            _beamCts?.Cancel();
            _beamCts?.Dispose();
            _beamCts = null;
        }
    }
}
