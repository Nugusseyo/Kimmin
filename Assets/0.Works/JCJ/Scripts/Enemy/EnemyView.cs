using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 연출 전용. Visual 자식만 교체하면 외형이 바뀐다.
    /// Animator에 있는 파라미터만 쓴다.
    /// 트리거: Attack, Hit, Die / bool: Moving, Telegraph, Stunned, Cheer / float: MoveSpeed, CycleOffset
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyView : MonoBehaviour
    {
        private const float ShrinkTime = 0.3f;
        private const float HitTwistTime = 0.25f;
        private const float MinIdleTime = 1.6f;
        private const float MaxIdleTime = 3.5f;
        private static readonly int AttackTrigger = Animator.StringToHash("Attack");
        private static readonly int HitTrigger = Animator.StringToHash("Hit");
        private static readonly int DieTrigger = Animator.StringToHash("Die");
        private static readonly int MovingBool = Animator.StringToHash("Moving");
        private static readonly int TelegraphBool = Animator.StringToHash("Telegraph");
        private static readonly int StunnedBool = Animator.StringToHash("Stunned");
        private static readonly int CheerBool = Animator.StringToHash("Cheer");
        private static readonly int MoveSpeedFloat = Animator.StringToHash("MoveSpeed");
        private static readonly int CycleOffsetFloat = Animator.StringToHash("CycleOffset");
        private static readonly int MoveState = Animator.StringToHash("Move");

        [SerializeField] internal Transform visual;
        [Tooltip("공격 애니메이션이 시작되고 실제로 맞는 순간까지의 시간. 예고 시간 안에서 미리 재생한다")]
        [SerializeField, Min(0)] internal float attackLead;
        [Tooltip("걷는 애니메이션을 그대로 재생할 때 발이 미끄러지지 않는 이동 속도(m/s)")]
        [SerializeField, Min(0.1f)] internal float strideSpeed = 3f;
        [Tooltip("맞을 때 몸이 좌우로 번갈아 비틀리는 각도. 큰 적은 작게 한다")]
        [SerializeField, Min(0)] internal float hitTwist = 12f;
        [Tooltip("가만히 서 있을 때 가끔 제자리에서 뛰는 높이(m). 0이면 뛰지 않는다")]
        [SerializeField, Min(0)] internal float idleHop;
        [Tooltip("쓰러지는 동작의 빠르기. 큰 적은 느리게 넘어져야 무거워 보인다. DeathImpact의 Delay도 함께 맞춘다")]
        [SerializeField, Range(0.3f, 1f)] internal float deathSpeed = 1f;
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
        private CrashDust crashDust;
        private Tween hitTween;
        private Vector3 baseScale;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private Vector3 bodyCenter;
        private float idleTimer;
        private float hitSide = 1f;
        private float poseTime;
        private bool standing;
        private bool cached;
        private bool charging;
        private bool stunned;

        /// <summary>공격 동작이 시작될 때 발생.</summary>
        internal event System.Action AttackPlayed;

        internal float AttackLead => attackLead;

        internal void PlaySpawn(float duration, bool isElite)
        {
            Cache();
            ResetVisual();
            Dress();
            tint.Elite = isElite;
            // 한꺼번에 나온 적이 발을 맞춰 걷지 않게 시작 지점을 흩뜨린다.
            if (CanAnimate(CycleOffsetFloat)) animator.SetFloat(CycleOffsetFloat, Random.value);
            if (duration <= 0f) return;
            if (spawnMotion)
            {
                spawnMotion.Play(visual, duration);
                return;
            }
            visual.localScale = Vector3.zero;
            visual.DOScale(baseScale, duration).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        internal void PlayHit()
        {
            tint.Flash();
            SetTrigger(HitTrigger);
            // 연사로 맞을 때마다 처음부터 다시 비틀면 떨리기만 하므로 끝난 뒤에 다시 비튼다.
            if (hitTwist <= 0f || hitTween.IsActive()) return;
            hitSide = -hitSide;
            hitTween = visual.DOPunchRotation(new Vector3(-0.4f, hitSide, -0.4f * hitSide) * hitTwist, HitTwistTime, 3)
                .SetLink(gameObject);
        }

        internal void PlayAttack()
        {
            AttackPlayed?.Invoke();
            RestartIdle();
            SetTrigger(AttackTrigger);
            if (parameters.Contains(AttackTrigger)) return;
            KillTween();
            visual.DOPunchScale(baseScale * 0.2f, 0.2f, 1).SetLink(gameObject);
        }

        internal void PlayCheer()
        {
            SetMoving(false, 0f);
            SetBool(CheerBool, true);
        }

        /// <param name="fallDistance">공중에 있던 적이 땅까지 떨어질 거리</param>
        /// <param name="groundY">소품이 떨어질 바닥 높이</param>
        /// <param name="push">마지막 공격이 민 방향과 세기(m/s)</param>
        internal void PlayDeath(float duration, float fallDistance, float groundY, Vector3 push)
        {
            EndTelegraph();
            SetStunned(false);
            tint.Enraged = false;
            tint.Rallied = false;
            standing = false;
            // 환호가 켜져 있으면 쓰러지다 말고 다시 일어나 손을 흔든다.
            SetBool(CheerBool, false);
            ForgetAttack();
            SetTrigger(DieTrigger);
            if (animator) animator.speed = deathSpeed;
            // 쓰러지는 애니메이션이 있으면 다 보여준 뒤 마지막에만 줄어든다.
            var shrink = parameters.Contains(DieTrigger) ? Mathf.Min(duration, ShrinkTime) : duration;
            Shrink(shrink, duration - shrink);
            var fallTime = Mathf.Max(0.1f, duration - shrink);
            // 땅에 누운 모습이 잠깐이라도 보인 뒤에 줄어들게 한다.
            var flight = new DeathFlight(visual, transform.forward, bodyCenter, fallDistance, push, fallTime * 0.85f);
            foreach (var prop in props) prop.Drop(transform, groundY, fallTime, flight.Velocity);
            var fly = DOVirtual.Float(0f, 1f, flight.Duration, ratio => flight.Pose(visual, ratio))
                .SetEase(Ease.Linear).SetTarget(visual).SetLink(gameObject);
            if (!crashDust) return;
            fly.OnComplete(() => crashDust.Play(new Vector3(visual.position.x, groundY, visual.position.z)));
        }

        /// <summary>움직이던 모습 그대로 있다가 마지막에 작아져 사라진다.</summary>
        internal void PlayVanish(float duration)
        {
            SetStunned(false);
            SetBool(CheerBool, false);
            ForgetAttack();
            // 공격 동작이 끝나기를 기다리면 선 채로 미끄러지며 달아난다.
            if (CanAnimate(MovingBool) && !IsRunning) animator.CrossFadeInFixedTime(MoveState, 0.1f, 0);
            Shrink(ShrinkTime, Mathf.Max(0f, duration - ShrinkTime));
        }

        internal void BeginTelegraph(float duration) => BeginTelegraph(duration, telegraphColor);

        internal void BeginTelegraph(float duration, Color color)
        {
            RestartIdle();
            tint.BeginTelegraph(duration, color);
            SetBool(TelegraphBool, true);
        }

        internal void EndTelegraph()
        {
            tint.EndTelegraph();
            SetBool(TelegraphBool, false);
        }

        /// <summary>큰 공격을 모으는 동안 몸이 부풀었다 줄었다 하게 한다.</summary>
        internal void BeginCharge()
        {
            Cache();
            charging = true;
            poseTime = 0f;
        }

        internal void EndCharge()
        {
            charging = false;
            if (cached && visual) visual.localScale = baseScale;
        }

        internal void SetMoving(bool moving, float speed)
        {
            SetBool(MovingBool, moving);
            // 몸이 큰 정예는 같은 속도여도 보폭이 넓어 발을 덜 움직인다.
            if (moving && CanAnimate(MoveSpeedFloat))
                animator.SetFloat(MoveSpeedFloat, speed / (strideSpeed * transform.localScale.x));
            if (standing == !moving) return;
            standing = !moving;
            RestartIdle();
        }

        internal void SetStunned(bool value)
        {
            Cache();
            stunned = value;
            tint.Stunned = value;
            SetBool(StunnedBool, value);
            if (stunEffect) stunEffect.SetActive(value);
            if (!value && visual) visual.localRotation = baseRotation;
        }

        /// <summary>하늘에서 떨어지는 동안 공격할 때처럼 확성기를 옆으로 든다.</summary>
        internal void SetBraced(bool value) => SetBool(TelegraphBool, value);

        internal void SetEnraged(bool value) => tint.Enraged = value;

        internal void SetRallied(bool value)
        {
            Cache();
            tint.Rallied = value;
        }

        private void Update()
        {
            TickTint(Time.deltaTime);
            TickIdle(Time.deltaTime);
            TickPose(Time.deltaTime);
        }

        private void TickPose(float deltaTime)
        {
            if (!cached || !visual) return;
            poseTime += deltaTime;
            if (charging)
            {
                var pulse = 1f + 0.07f * (0.5f + 0.5f * Mathf.Sin(poseTime * 9f));
                visual.localScale = baseScale * pulse;
            }
            if (stunned)
                visual.localRotation = baseRotation * Quaternion.Euler(6f * Mathf.Sin(poseTime * 5f), 0f,
                    11f * Mathf.Sin(poseTime * 7.5f));
        }

        internal void TickTint(float deltaTime)
        {
            if (cached) tint.Tick(deltaTime);
        }

        // 자리가 나기를 기다리거나 환호하는 적이 제자리에서 들썩이게 한다.
        internal void TickIdle(float deltaTime)
        {
            if (!standing || idleHop <= 0f) return;
            idleTimer -= deltaTime;
            if (idleTimer > 0f) return;
            RestartIdle();
            visual.DOLocalJump(basePosition, idleHop, 2, 0.55f).SetLink(gameObject);
        }

        private void RestartIdle() => idleTimer = Random.Range(MinIdleTime, MaxIdleTime);

        private void OnDisable()
        {
            if (cached) ResetVisual();
        }

        private void ResetVisual()
        {
            KillTween();
            standing = false;
            charging = false;
            stunned = false;
            foreach (var prop in props)
                if (prop) prop.Restore();
            if (stunEffect) stunEffect.SetActive(false);
            if (animator) animator.speed = 1f;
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
            visual.DOScale(Vector3.zero, duration).SetEase(Ease.InBack).SetDelay(delay).SetLink(gameObject);
        }

        private void KillTween()
        {
            if (spawnMotion) spawnMotion.Stop();
            if (!visual) return;
            visual.DOKill();
            visual.localScale = baseScale;
            // 등장 연출 도중에 죽어도 공중에 남지 않게 한다.
            visual.localPosition = basePosition;
            visual.localRotation = baseRotation;
        }

        // 풀에 반납되며 꺼지는 중에 호출하면 Animator가 경고를 낸다.
        private bool CanAnimate(int id) => parameters.Contains(id) && animator.isActiveAndEnabled;

        private bool IsRunning => !animator.IsInTransition(0)
                                  && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == MoveState;

        // 휘두르기로 한 바로 그 프레임에 죽거나 물러나면, 남은 신호가 뒤늦게 공격 동작을 시작한다.
        private void ForgetAttack()
        {
            if (CanAnimate(AttackTrigger)) animator.ResetTrigger(AttackTrigger);
        }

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
            baseRotation = visual.localRotation;
            var body = visual.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (body) bodyCenter = visual.InverseTransformPoint(body.bounds.center);
            tint = new EnemyTint(visual, stunEffect);
            spawnMotion = GetComponent<EnemySpawnMotion>();
            crashDust = GetComponentInChildren<CrashDust>(true);
            props = visual.GetComponentsInChildren<EnemyProp>(true);
            foreach (var target in visual.GetComponentsInChildren<Renderer>(true))
                if (System.Array.IndexOf(outfits, target.sharedMaterial) >= 0) dressed.Add(target);

            animator = visual.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.runtimeAnimatorController) return;
            foreach (var parameter in animator.parameters) parameters.Add(parameter.nameHash);
        }
    }
}
