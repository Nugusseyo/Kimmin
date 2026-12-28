using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>약점 명중 이벤트를 받아 데미지 숫자와 히트 마커를 재생한다.</summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(WeakPointHud))]
    public sealed class HitFeedbackHud : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;

        [SerializeField] internal DamageNumber numberPrefab;
        [SerializeField] internal HitMarkerGraphic hitMarker;
        [Tooltip("넘으면 가장 오래된 숫자부터 지운다")]
        [SerializeField, Min(1)] private int maxNumbers = 24;

        private readonly List<DamageNumber> numbers = new List<DamageNumber>();
        private PrefabPool<DamageNumber> pool;
        private WeakPointHud hud;
        private float nextSide = 1f;

        private void Awake()
        {
            hud = GetComponent<WeakPointHud>();
            pool = new PrefabPool<DamageNumber>(transform, maxNumbers);
        }

        private void OnEnable()
        {
            EnemyEvents.WeakPointHit += OnWeakPointHit;
            if (hitMarker) hitMarker.Stop();
        }

        private void OnDisable()
        {
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
            numbers.Clear();
            pool.ReleaseAll();
            if (hitMarker) hitMarker.Stop();
        }

        private void OnDestroy() => pool.Dispose();

        private void OnWeakPointHit(WeakPointHitInfo info)
        {
            if (hitMarker) hitMarker.Play(info.Broke || info.Killed);
            if (!numberPrefab) return;

            foreach (var number in numbers)
                if (number.TryMerge(info)) return;

            if (numbers.Count >= maxNumbers) RemoveAt(0);
            var created = pool.Get(numberPrefab, Vector3.zero, Quaternion.identity);
            created.Show(info, nextSide);
            nextSide = -nextSide;
            numbers.Add(created);
        }

        private void LateUpdate()
        {
            var view = hud.ViewCamera;
            if (!view) return;

            var resolution = view.pixelHeight / ReferenceHeight;
            if (hitMarker) hitMarker.Tick(hud.AimPoint, resolution, Time.deltaTime);
            for (var i = numbers.Count - 1; i >= 0; i--)
                if (!numbers[i].Tick(view, resolution, Time.deltaTime)) RemoveAt(i);
        }

        private void RemoveAt(int index)
        {
            var number = numbers[index];
            numbers.RemoveAt(index);
            pool.Release(number);
        }
    }
}
