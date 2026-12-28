using DG.Tweening;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>켜질 때 튀어나오는 짧은 움직임. 시간이 멈춘 화면에서도 움직인다.</summary>
    public sealed class PopIn : MonoBehaviour
    {
        [SerializeField, Min(0)] private float delay;
        [SerializeField, Min(0.01f)] private float duration = 0.32f;

        private void OnEnable()
        {
            transform.DOKill();
            transform.localScale = Vector3.zero;
            transform.DOScale(1f, duration).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
    }
}
