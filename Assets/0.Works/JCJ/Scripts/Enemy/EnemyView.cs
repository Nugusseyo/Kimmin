using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 연출 전용. Visual 자식만 교체하면 외형이 바뀐다.
    /// Animator에 있는 파라미터만 쓴다.
    /// 트리거: Attack, Hit, Die / bool: Moving, Telegraph, Stunned, Cheer / float: MoveSpeed
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyView : MonoBehaviour
    {
        private const float ShrinkTime = 0.3f;
        private static readonly int AttackTrigger = Animator.StringToHash("Attack");
        private static readonly int HitTrigger = Animator.StringToHash("Hit");
        private static readonly int DieTrigger = Animator.StringToHash("Die");
        private static readonly int MovingBool = Animator.StringToHash("Moving");
        private static readonly int TelegraphBool = Animator.StringToHash("Telegraph");
        private static readonly int StunnedBool = Animator.StringToHash("Stunned");
        private static readonly int CheerBool = Animator.StringToHash("Cheer");
        private static readonly int MoveSpeedFloat = Animator.StringToHash("MoveSpeed");

        [SerializeField] internal Transform visual;
        [Tooltip("공격 애니메이션이 시작되고 실제로 맞는 순간까지의 시간. 예고 시간 안에서 미리 재생한다")]
        [SerializeField, Min(0)] internal float attackLead;
        [Tooltip("걷는 애니메이션을 그대로 재생할 때 발이 미끄러지지 않는 이동 속도(m/s)")]
        [SerializeField, Min(0.1f)] internal float strideSpeed = 3f;
        [Tooltip("기절한 동안만 켜는 것(머리 위 별 등). 비워도 된다")]
        [SerializeField] internal GameObject stunEffect;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.15f, 0.05f);
        [Tooltip("스폰될 때 이 중 하나로 갈아입는다. 비우면 그대로 둔다")]
        [SerializeField] internal Material[] outfits = System.Array.Empty<Material>();

        private readonly HashSet<int> parameters = new HashSet<int>();
        private readonly List<Renderer> dressed = new List<Renderer>();
        private Animator animator;
        private EnemyTint tint;
        private EnemyProp[] props;
        private EnemySpawnMotion spawnMotion;
        private Tween scaleTween;
        private Tween fallTween;
        private Vector3 baseScale;
        private Vector3 basePosition;
        private bool cached;

        /// <summary>공격 동작이 시작될 때 발생.</summary>
        internal event System.Action AttackPlayed;

        internal float AttackLead => attackLead;

        internal void PlaySpawn(float duration)
        {
            Cache();
            ResetVisual();
            Dress();
            // 한꺼번에 나온 적이 발을 맞춰 걷지 않게 시작 지점을 흩뜨린다.
            if (animator && animator.isActiveAndEnabled) animator.Play(0, 0, Random.value);
            if (duration <= 0f) return;
            if (spawnMotion)
            {
                spawnMotion.Play(visual, duration);
                return;
            }
            visual.localScale = Vector3.zero;
            scaleTween = visual.DOScale(baseScale, duration).SetEase(Ease.OutBack);
        }

        internal void PlayHit()
        {
            tint.Flash();
            SetTrigger(HitTrigger);
        }

        internal void PlayAttack()
        {
            AttackPlayed?.Invoke();
            SetTrigger(AttackTrigger);
            if (parameters.Contains(AttackTrigger)) return;
            KillTween();
            scaleTween = visual.DOPunchScale(baseScale * 0.2f, 0.2f, 1);
        }

        internal void PlayCheer()
        {
            SetMoving(false, 0f);
            SetBool(CheerBool, true);
        }

        /// <param name="fallDistance">공중에 있던 적이 땅까지 떨어질 거리</param>
        /// <param name="groundY">소품이 떨어질 바닥 높이</param>
        internal void PlayDeath(float duration, float fallDistance, float groundY)
        {
            EndTelegraph();
            SetStunned(false);
            tint.Enraged = false;
            SetTrigger(DieTrigger);
            // 쓰러지는 애니메이션이 있으면 다 보여준 뒤 마지막에만 줄어든다.
            var shrink = parameters.Contains(DieTrigger) ? Mathf.Min(duration, ShrinkTime) : duration;
            Shrink(shrink, duration - shrink);
            foreach (var prop in props) prop.Drop(transform, groundY, Mathf.Max(0.1f, duration - shrink));
            if (fallDistance <= 0f) return;
            var bottom = visual.position + Vector3.down * fallDistance;
            fallTween = visual.DOMoveY(bottom.y, Mathf.Max(0.1f, duration - shrink)).SetEase(Ease.InQuad);
        }

        /// <summary>움직이던 모습 그대로 있다가 마지막에 작아져 사라진다.</summary>
        internal void PlayVanish(float duration)
        {
            SetStunned(false);
            Shrink(ShrinkTime, Mathf.Max(0f, duration - ShrinkTime));
        }

        internal void BeginTelegraph(float duration) => BeginTelegraph(duration, telegraphColor);

        internal void BeginTelegraph(float duration, Color color)
        {
            tint.BeginTelegraph(duration, color);
            SetBool(TelegraphBool, true);
        }

        internal void EndTelegraph()
        {
            tint.EndTelegraph();
            SetBool(TelegraphBool, false);
        }

        internal void SetMoving(bool moving, float speed)
        {
            SetBool(MovingBool, moving);
            if (moving && CanAnimate(MoveSpeedFloat)) animator.SetFloat(MoveSpeedFloat, speed / strideSpeed);
        }

        internal void SetStunned(bool value)
        {
            tint.Stunned = value;
            SetBool(StunnedBool, value);
            if (stunEffect) stunEffect.SetActive(value);
        }

        internal void SetEnraged(bool value) => tint.Enraged = value;

        private void Update() => TickTint(Time.deltaTime);

        internal void TickTint(float deltaTime)
        {
            if (cached) tint.Tick(deltaTime);
        }

        private void OnDisable()
        {
            if (cached) ResetVisual();
        }

        private void ResetVisual()
        {
            KillTween();
            fallTween?.Kill();
            fallTween = null;
            if (visual) visual.localPosition = basePosition;
            foreach (var prop in props)
                if (prop) prop.Restore();
            if (stunEffect) stunEffect.SetActive(false);
            tint.Reset();
        }

        private void Dress()
        {
            if (outfits.Length == 0) return;
            var outfit = outfits[Random.Range(0, outfits.Length)];
            foreach (var target in dressed) target.sharedMaterial = outfit;
        }

        private void Shrink(float duration, float delay)
        {
            KillTween();
            scaleTween = visual.DOScale(Vector3.zero, duration).SetEase(Ease.InBack).SetDelay(delay);
        }

        private void KillTween()
        {
            if (spawnMotion) spawnMotion.Stop();
            scaleTween?.Kill();
            scaleTween = null;
            if (!visual) return;
            visual.localScale = baseScale;
            // 등장 연출 도중에 죽어도 공중에 남지 않게 한다.
            visual.localPosition = basePosition;
        }

        // 풀에 반납되며 꺼지는 중에 호출하면 Animator가 경고를 낸다.
        private bool CanAnimate(int id) => parameters.Contains(id) && animator.isActiveAndEnabled;

        private void SetTrigger(int id)
        {
            if (CanAnimate(id)) animator.SetTrigger(id);
        }

        private void SetBool(int id, bool value)
        {
            if (CanAnimate(id)) animator.SetBool(id, value);
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;

            if (!visual) visual = transform;
            baseScale = visual.localScale;
            basePosition = visual.localPosition;
            tint = new EnemyTint(visual, stunEffect);
            spawnMotion = GetComponent<EnemySpawnMotion>();
            props = visual.GetComponentsInChildren<EnemyProp>(true);
            foreach (var target in visual.GetComponentsInChildren<Renderer>(true))
                if (System.Array.IndexOf(outfits, target.sharedMaterial) >= 0) dressed.Add(target);

            animator = visual.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.runtimeAnimatorController) return;
            foreach (var parameter in animator.parameters) parameters.Add(parameter.nameHash);
        }
    }
}
