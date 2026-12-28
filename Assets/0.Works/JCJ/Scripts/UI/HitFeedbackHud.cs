using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>명중 이벤트를 받아 데미지 숫자와 히트 마커를 재생한다.</summary>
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

        /// <summary>데미지 숫자를 보여줄지. 설정 화면에서 끌 때 쓴다. 히트 마커는 남는다.</summary>
        public bool ShowNumbers { get; set; } = true;

        private void Awake()
        {
            hud = GetComponent<WeakPointHud>();
            pool = new PrefabPool<DamageNumber>(transform, maxNumbers);
        }

        private void OnEnable()
        {
            EnemyEvents.BodyHit += OnBodyHit;
            EnemyEvents.WeakPointHit += OnWeakPointHit;
            EnemyEvents.ProjectileShotDown += OnProjectileShotDown;
            if (hitMarker) hitMarker.Stop();
        }

        private void OnDisable()
        {
            EnemyEvents.BodyHit -= OnBodyHit;
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
            EnemyEvents.ProjectileShotDown -= OnProjectileShotDown;
            numbers.Clear();
            pool.ReleaseAll();
            if (hitMarker) hitMarker.Stop();
        }

        private void OnDestroy() => pool.Dispose();

        private void OnBodyHit(BodyHitInfo info)
        {
            var style = info.Killed ? HitStyle.Finish : info.Blocked ? HitStyle.Blocked : HitStyle.Body;
            Show(info.Enemy, info.Damage, info.Position, style);
        }

        private void OnWeakPointHit(WeakPointHitInfo info) => Show(info.WeakPoint, info.Damage, info.Position,
            info.Broke || info.Killed ? HitStyle.Finish : HitStyle.WeakPoint);

        private void OnProjectileShotDown(ProjectileShotDownInfo info)
        {
            if (hitMarker) hitMarker.Play(HitStyle.WeakPoint);
        }

        private void Show(object source, float damage, Vector3 position, HitStyle style)
        {
            if (hitMarker) hitMarker.Play(style);
            if (!numberPrefab || !ShowNumbers) return;

            foreach (var number in numbers)
                if (number.TryAdd(source, damage, style)) return;

            if (numbers.Count >= maxNumbers) RemoveAt(0);
            var created = pool.Get(numberPrefab, Vector3.zero, Quaternion.identity);
            created.Show(source, position, nextSide);
            created.TryAdd(source, damage, style);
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
