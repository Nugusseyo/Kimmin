using DG.Tweening;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>바리케이드가 부서지는 순간 그 자리에 알림을 띄운다. 이때부터 근접 적이 플레이어를 직접 때린다.</summary>
    [RequireComponent(typeof(BarricadeHealth))]
    public sealed class BarricadeBreakNotice : MonoBehaviour
    {
        [Tooltip("평소에는 꺼 두는 알림")]
        [SerializeField] private CanvasGroup notice;
        [SerializeField, Min(0)] private float duration = 2.5f;

        private BarricadeHealth health;

        private void Awake() => health = GetComponent<BarricadeHealth>();
        private void OnEnable() => health.Damaged += OnDamaged;
        private void OnDisable() => health.Damaged -= OnDamaged;

        private void OnDamaged()
        {
            if (health.IsAlive) return;
            notice.gameObject.SetActive(true);
            DOTween.Sequence().SetLink(gameObject)
                .Append(notice.transform.DOScale(1f, 0.25f).From(1.6f).SetEase(Ease.OutBack))
                .Join(notice.DOFade(1f, 0.1f).From(0f))
                .AppendInterval(duration)
                .Append(notice.DOFade(0f, 0.3f))
                .OnComplete(() => notice.gameObject.SetActive(false));
        }
    }
}
