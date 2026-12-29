using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 맞으면 배율을 적용해 본체에 전달하는 부위. 크기는 반지름 값으로만 조절한다.
    /// 판정만 맡고, 화면 표시는 WeakPointHud가 한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class EnemyWeakPoint : MonoBehaviour, IDamageable
    {
        [SerializeField] internal string label = "약점";
        [SerializeField, Min(0.02f)] internal float radius = 0.25f;
        [SerializeField, Min(1)] internal float damageMultiplier = 2f;
        [Tooltip("끄면 보스 패턴 등이 열어줄 때만 맞는다")]
        [SerializeField] internal bool alwaysExposed = true;
        [SerializeField] internal bool breakable;
        [SerializeField, Min(1)] internal float breakHealth = 100f;
        [Tooltip("지정하면 애니메이션 중 이 본을 따라간다")]
        [SerializeField] internal Transform followBone;

        private Enemy owner;
        private Collider hitCollider;
        private Vector3 boneOffset;
        private float maxBreakHealth = 1f;
        private float remainingBreakHealth;
        private bool exposed;
        private bool hittable;
        private bool cached;

        // 풀에서 재사용되므로 밖에서는 EnemyEvents.WeakPointHit을 쓴다.
        internal event Action<EnemyWeakPoint> Hit;
        internal event Action<EnemyWeakPoint> Broken;

        /// <summary>실제로 맞는 반지름(m). 정예처럼 커진 적은 약점도 커진다.</summary>
        public float Radius => transform.lossyScale.x * 0.5f;
        /// <summary>남은 내구도 비율. 파괴할 수 없는 약점은 음수.</summary>
        public float BreakRatio => breakable ? Mathf.Clamp01(remainingBreakHealth / maxBreakHealth) : -1f;

        public bool IsBroken { get; private set; }
        internal bool IsOnBoss => owner && owner.Data.IsBoss;
        public bool IsAlive => exposed && !IsBroken && owner && owner.Health.IsAlive;

        /// <param name="healthScale">적의 체력 배율. 부수는 데 드는 피해도 함께 늘린다</param>
        internal void ResetState(Enemy enemy, float healthScale)
        {
            Cache();
            owner = enemy;
            maxBreakHealth = breakHealth * healthScale;
            Restore(alwaysExposed);
        }

        /// <summary>몸을 맞힐 수 없는 동안(등장)에는 열려 있는 약점도 맞지 않게 한다.</summary>
        internal void SetHittable(bool value)
        {
            hittable = value;
            hitCollider.enabled = exposed && hittable;
        }

        /// <summary>내구도를 회복한 상태로 약점을 연다. 보스 패턴에서 사용한다.</summary>
        public void Open() => Restore(true);

        public void SetExposed(bool value)
        {
            Cache();
            exposed = value && !IsBroken;
            hitCollider.enabled = exposed && hittable;
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive || !(info.Amount > 0f)) return;

            var hit = info.Through(HitPart.WeakPoint, damageMultiplier);
            var position = info.PointOr(transform.position);
            owner.Health.TakeDamage(hit);
            if (breakable) remainingBreakHealth -= info.Amount;

            var killed = !owner.Health.IsAlive;
            var broke = breakable && !killed && remainingBreakHealth <= 0f;
            Hit?.Invoke(this);
            if (broke)
            {
                IsBroken = true;
                SetExposed(false);
                Broken?.Invoke(this);
            }
            EnemyEvents.RaiseWeakPointHit(new WeakPointHitInfo(owner, this, hit.Amount, position, broke, killed));
        }

        internal bool IsOwnBody(Collider other) => other.GetComponentInParent<Enemy>() == owner;

        internal void ApplyRadius() => transform.localScale = Vector3.one * (radius * 2f);

        private void Restore(bool expose)
        {
            IsBroken = false;
            remainingBreakHealth = maxBreakHealth;
            SetExposed(expose);
        }

        private void LateUpdate()
        {
            if (cached && followBone) transform.position = followBone.TransformPoint(boneOffset);
        }

        private void OnValidate() => ApplyRadius();

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            hitCollider = GetComponent<Collider>();
            // 프리팹에서 배치한 자세를 기준으로 본과의 상대 위치를 기억한다.
            if (followBone) boneOffset = followBone.InverseTransformPoint(transform.position);
        }
    }
}
