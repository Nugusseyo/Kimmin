using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>명중 이벤트를 받아 데미지 숫자와 히트 마커를 재생한다.</summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(WeakPointHud))]
    public sealed class HitFeedbackHud : MonoBehaviour
    {
        [SerializeField] internal DamageNumber numberPrefab;
        [SerializeField] internal HitMarkerGraphic hitMarker;
        [Tooltip("넘으면 가장 오래된 숫자부터 지운다")]
        [SerializeField, Min(1)] private int maxNumbers = 24;

        private readonly List<DamageNumber> numbers = new List<DamageNumber>();
        private PrefabPool<DamageNumber> pool;
        private WeakPointHud hud;
        private float nextSide = 1f;

        internal IReadOnlyList<DamageNumber> Numbers => numbers;

        /// <summary>데미지 숫자를 보여줄지. 설정 화면에서 끌 때 쓴다. 히트 마커는 남는다.</summary>
        public bool ShowNumbers { get; set; } = true;

        private void Awake()
        {
            hud = GetComponent<WeakPointHud>();
            pool = new PrefabPool<DamageNumber>(hud.worldLayer, maxNumbers);
        }

        private void OnEnable()
        {
            EnemyEvents.BodyHit += OnBodyHit;
            EnemyEvents.WeakPointHit += OnWeakPointHit;
            EnemyEvents.ProjectileShotDown += OnProjectileShotDown;
            hitMarker.Stop();
        }

        private void OnDisable()
        {
            EnemyEvents.BodyHit -= OnBodyHit;
            EnemyEvents.WeakPointHit -= OnWeakPointHit;
            EnemyEvents.ProjectileShotDown -= OnProjectileShotDown;
            numbers.Clear();
            pool.ReleaseAll();
            hitMarker.Stop();
        }

        private void OnDestroy() => pool.Dispose();

        private void OnBodyHit(BodyHitInfo info)
        {
            var style = info.Killed ? HitStyle.Finish : info.Blocked ? HitStyle.Blocked : HitStyle.Body;
            // 몸 한가운데로 들어온 피해는 쪼기나 폭발에 휩쓸린 것이다. 조준점에 표시하면 지금 쏜 탄이 맞은 줄 안다.
            if (info.Position != info.Enemy.AttachPoint.position) hitMarker.Play(style);
            ShowNumber(info.Enemy, info.Damage, info.Position, style);
        }

        private void OnWeakPointHit(WeakPointHitInfo info)
        {
            var style = info.Broke || info.Killed ? HitStyle.Finish : HitStyle.WeakPoint;
            hitMarker.Play(style);
            ShowNumber(info.WeakPoint, info.Damage, info.Position, style);
        }

        private void OnProjectileShotDown(ProjectileShotDownInfo info) => hitMarker.Play(HitStyle.WeakPoint);

        private void ShowNumber(object source, float damage, Vector3 position, HitStyle style)
        {
            if (!ShowNumbers) return;

            foreach (var number in numbers)
                if (number.TryAdd(source, damage, style)) return;

            if (numbers.Count >= maxNumbers) RemoveAt(0);
            var created = pool.Get(numberPrefab, Vector3.zero, Quaternion.identity);
            created.Show(source, position, nextSide);
            created.TryAdd(source, damage, style);
            nextSide = -nextSide;
            numbers.Add(created);
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            var view = hud.ViewCamera;
            if (!view) return;

            var resolution = HudScale.Follow(view);
            hitMarker.Tick(hud.AimPoint, resolution, deltaTime);
            for (var i = numbers.Count - 1; i >= 0; i--)
                if (!numbers[i].Tick(view, resolution, deltaTime)) RemoveAt(i);
        }

        private void RemoveAt(int index)
        {
            var number = numbers[index];
            numbers.RemoveAt(index);
            pool.Release(number);
        }
    }
}
