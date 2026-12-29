using JCJ;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>연인이 보낸 하트. 휘어 날아가 적 한 마리를 처치한다. 가는 동안 적이 사라지면 함께 사라진다.</summary>
    public class PartnerHeart : MonoBehaviour
    {
        [Tooltip("적에게 닿을 때까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float flyTime = 0.55f;
        [Tooltip("하트가 하나씩 차례로 떠나는 간격(초)")]
        [SerializeField, Min(0f)] private float launchInterval = 0.12f;
        [Tooltip("날아가는 길이 옆과 위로 휘는 정도(m)")]
        [SerializeField] private Vector2 curve = new(2.5f, 2.5f);
        [Tooltip("쓰러지는 적이 밀려나는 속도(m/s)")]
        [SerializeField, Min(0f)] private float knockback = 6f;
        [Tooltip("적에게 닿는 순간의 파티클. 다 나오면 스스로 사라진다")]
        [SerializeField] private ParticleSystem hitEffect;

        private Enemy _target;
        private Vector3 _start;
        private Vector3 _bend;
        private float _progress;

        /// <param name="order">몇 번째로 떠나는지. 하트마다 번갈아 반대쪽으로 휜다</param>
        public void Init(Enemy target, int order)
        {
            _target = target;
            _start = transform.position;
            _progress = -order * launchInterval / flyTime;

            Vector3 side = Vector3.Cross(Vector3.up, target.transform.position - _start).normalized;
            _bend = side * (order % 2 == 0 ? curve.x : -curve.x) + Vector3.up * curve.y;
            transform.localScale = Vector3.zero;
        }

        private void Update()
        {
            if (!_target.IsAlive)
            {
                Destroy(gameObject);
                return;
            }

            _progress += Time.deltaTime / flyTime;
            if (_progress < 0f) return;

            float time = Mathf.Min(1f, _progress);
            Vector3 end = _target.AttachPoint.position;
            // 가운데에서 가장 많이 휘고 양 끝에서는 휘지 않는다.
            transform.position = Vector3.Lerp(_start, end, time) + _bend * (4f * time * (1f - time));
            transform.localScale = Vector3.one * Mathf.Min(1f, time * 5f);
            if (time < 1f) return;

            Instantiate(hitEffect, end, Quaternion.identity);
            EnemyHealth health = _target.Health;
            // 쉴드가 피해를 줄이는 적도 한 번에 쓰러지게, 쉴드에 줄지 않는 피해로 준다.
            health.TakeDamage(new DamageInfo(health.Current + health.ShieldCurrent, end, end - _start, knockback,
                shield: ShieldRule.Corrode));
            Destroy(gameObject);
        }
    }
}
