using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 연출 전용. Visual 자식만 교체하면 외형이 바뀐다.
    /// Animator에 Spawn / Attack / Hit / Die 트리거와 Moving / Telegraph bool이 있으면 함께 실행한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyView : MonoBehaviour
    {
        private const float FlashDuration = 0.12f;
        private const float DeathShrinkTime = 0.3f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int SpawnTrigger = Animator.StringToHash("Spawn");
        private static readonly int AttackTrigger = Animator.StringToHash("Attack");
        private static readonly int HitTrigger = Animator.StringToHash("Hit");
        private static readonly int DieTrigger = Animator.StringToHash("Die");
        private static readonly int MovingBool = Animator.StringToHash("Moving");
        private static readonly int TelegraphBool = Animator.StringToHash("Telegraph");

        [SerializeField] internal Transform visual;
        [Tooltip("공격 애니메이션이 시작되고 실제로 맞는 순간까지의 시간. 예고 시간 안에서 미리 재생한다")]
        [SerializeField, Min(0)] internal float attackLead;
        [SerializeField] private Color hitColor = Color.white;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.15f, 0.05f);
        [SerializeField] private Color stunColor = new Color(0.3f, 0.6f, 1f);

        private readonly struct TintSlot
        {
            public readonly Renderer Renderer;
            public readonly int Index;
            public readonly Color Color;
            public TintSlot(Renderer renderer, int index, Color color)
            {
                Renderer = renderer;
                Index = index;
                Color = color;
            }
        }

        private readonly HashSet<int> parameters = new HashSet<int>();
        private readonly List<TintSlot> tintSlots = new List<TintSlot>();
        private MaterialPropertyBlock block;
        private Animator animator;
        private EnemyProp[] props;
        private EnemySpawnMotion spawnMotion;
        private Tween scaleTween;
        private Tween fallTween;
        private Vector3 baseScale;
        private Vector3 basePosition;
        private float flashTimer;
        private bool telegraphing;
        private bool stunned;
        private bool tinted;
        private bool cached;

        /// <summary>공격 동작이 시작될 때 발생.</summary>
        internal event System.Action AttackPlayed;

        public float AttackLead => attackLead;

        public void PlaySpawn(float duration)
        {
            Cache();
            ResetVisual();
            SetTrigger(SpawnTrigger);
            if (duration <= 0f) return;
            if (spawnMotion)
            {
                spawnMotion.Play(visual, duration);
                return;
            }
            visual.localScale = Vector3.zero;
            scaleTween = visual.DOScale(baseScale, duration).SetEase(Ease.OutBack);
        }

        public void PlayHit()
        {
            flashTimer = FlashDuration;
            SetTrigger(HitTrigger);
        }

        public void PlayAttack()
        {
            AttackPlayed?.Invoke();
            SetTrigger(AttackTrigger);
            if (parameters.Contains(AttackTrigger)) return;
            KillTween();
            scaleTween = visual.DOPunchScale(baseScale * 0.2f, 0.2f, 1);
        }

        /// <param name="fallDistance">공중에 있던 적이 땅까지 떨어질 거리</param>
        /// <param name="groundY">소품이 떨어질 바닥 높이</param>
        public void PlayDeath(float duration, float fallDistance, float groundY)
        {
            SetTelegraph(false);
            stunned = false;
            SetTrigger(DieTrigger);
            KillTween();
            // 쓰러지는 애니메이션이 있으면 다 보여준 뒤 마지막에만 줄어든다.
            var shrink = parameters.Contains(DieTrigger) ? Mathf.Min(duration, DeathShrinkTime) : duration;
            scaleTween = visual.DOScale(Vector3.zero, shrink).SetEase(Ease.InBack).SetDelay(duration - shrink);
            foreach (var prop in props) prop.Drop(transform, groundY, Mathf.Max(0.1f, duration - shrink));
            if (fallDistance <= 0f) return;
            var bottom = visual.position + Vector3.down * fallDistance;
            fallTween = visual.DOMoveY(bottom.y, Mathf.Max(0.1f, duration - shrink)).SetEase(Ease.InQuad);
        }

        public void SetTelegraph(bool value)
        {
            telegraphing = value;
            SetBool(TelegraphBool, value);
        }

        public void SetMoving(bool value) => SetBool(MovingBool, value);
        public void SetStunned(bool value) => stunned = value;

        private void Update()
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer > 0f) ApplyTint(hitColor, 0.75f * flashTimer / FlashDuration);
            else if (stunned) ApplyTint(stunColor, 0.7f);
            else if (telegraphing) ApplyTint(telegraphColor, Mathf.PingPong(Time.time * 6f, 0.6f));
            else ClearTint();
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
            flashTimer = 0f;
            telegraphing = stunned = false;
            ClearTint();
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

        // material에 접근하면 머티리얼이 복제되므로 PropertyBlock만 사용한다.
        private void ApplyTint(Color color, float amount)
        {
            tinted = true;
            foreach (var slot in tintSlots)
            {
                if (!slot.Renderer) continue;
                block.SetColor(BaseColor, Color.Lerp(slot.Color, color, amount));
                slot.Renderer.SetPropertyBlock(block, slot.Index);
            }
        }

        private void ClearTint()
        {
            if (!tinted) return;
            tinted = false;
            foreach (var slot in tintSlots)
                if (slot.Renderer) slot.Renderer.SetPropertyBlock(null, slot.Index);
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
            block = new MaterialPropertyBlock();
            spawnMotion = GetComponent<EnemySpawnMotion>();
            props = visual.GetComponentsInChildren<EnemyProp>(true);
            foreach (var target in visual.GetComponentsInChildren<Renderer>(true))
            {
                var materials = target.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                    if (materials[i] && materials[i].HasProperty(BaseColor))
                        tintSlots.Add(new TintSlot(target, i, materials[i].GetColor(BaseColor)));
            }

            animator = visual.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.runtimeAnimatorController) return;
            foreach (var parameter in animator.parameters) parameters.Add(parameter.nameHash);
        }
    }
}
