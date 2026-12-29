using System;
using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    public enum EnemyState
    {
        Inactive,
        Spawning,
        Approaching,
        Attacking,
        /// <summary>플레이어가 쓰러져 환호하는 중.</summary>
        Celebrating,
        /// <summary>생존 시간이 끝나 물러나는 중.</summary>
        Retreating,
        Dead,
    }

    /// <summary>적의 상태만 조율한다. 체력, 이동, 공격, 연출은 각 컴포넌트가 맡는다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth), typeof(EnemyMover))]
    public sealed class Enemy : MonoBehaviour
    {
        private const float RetreatTime = 2.5f;
        // 최대 체력만큼의 피해가 죽는 몸을 미는 속도(m/s).
        private const float DeathPush = 4f;

        [SerializeField] internal EnemyData data;
        [Tooltip("딱따구리처럼 적에게 붙는 무기가 따라갈 위치")]
        [SerializeField] internal Transform attachPoint;

        private EnemyHealth health;
        private EnemyMover mover;
        private EnemyAttack attack;
        private EnemyView view;
        private EnemyWeakPoint[] weakPoints;
        private readonly List<Collider> bodyColliders = new List<Collider>();
        private EnemyContext context;
        private EnemyPower power = EnemyPower.Normal;
        private Vector3 hitPush;
        private int hitFrame;
        private float hitGold = 1f;
        private float headHeight = 1.5f;
        private float bodyBottom;
        private float bodyWidth = 1f;
        private float lastDamageTime;
        private float timer;
        private float rallyDamageScale = 1f;
        private bool cached;

        /// <summary>처치된 순간 발생. 풀에 반납되면 구독이 자동으로 비워진다.</summary>
        public event Action<Enemy> Died;
        /// <summary>처치 여부와 관계없이 사라질 때 발생. 붙어 있던 무기는 여기서도 떨어져야 한다.</summary>
        public event Action<Enemy> Despawned;
        /// <summary>사망이나 후퇴 연출이 끝나 풀에 반납해도 될 때 스포너에 알린다.</summary>
        internal event Action<Enemy> Finished;

        public EnemyState State { get; private set; }
        public EnemyData Data => data;
        public EnemyHealth Health => health;
        public IReadOnlyList<EnemyWeakPoint> WeakPoints => weakPoints;
        /// <summary>피격 범위의 맨 위. 체력바를 띄우는 위치.</summary>
        public Vector3 HeadPosition => transform.position + Vector3.up * (headHeight * power.Scale);
        public float BodyWidth => bodyWidth * power.Scale;
        /// <summary>몸집의 배율. 정예는 1보다 크다.</summary>
        internal float BodyScale => power.Scale;
        /// <summary>더 크고 강하며 골드를 많이 주는 정예인지.</summary>
        public bool IsElite => power.IsElite;
        /// <summary>처치하면 받는 골드.</summary>
        public int Gold => Mathf.RoundToInt(data.Gold * power.Gold);
        /// <summary>한동안 맞지 않다가 다시 맞기 직전의 체력 비율. 체력바 잔상의 시작점.</summary>
        internal float RatioBeforeHit => health ? health.RatioBeforeHit : 1f;
        /// <summary>한동안 맞지 않다가 다시 맞기 직전의 쉴드 비율.</summary>
        internal float ShieldRatioBeforeHit => health ? health.ShieldRatioBeforeHit : 0f;
        internal bool DamagedRecently => Time.time - lastDamageTime < 0.5f;
        public Transform AttachPoint => attachPoint ? attachPoint : transform;
        public bool IsAlive => State is EnemyState.Spawning or EnemyState.Approaching
            or EnemyState.Attacking or EnemyState.Celebrating;
        /// <summary>보스가 줄을 세우는 동안처럼, 살아 있어도 걷거나 치지 않는다.</summary>
        public bool IsHeld { get; private set; }
        /// <summary>보스 연설로 잠시 빨라지고 세진 상태.</summary>
        public bool IsRallied => rallyDamageScale > 1f;
        internal float RallyDamageScale => rallyDamageScale;
        /// <summary>웨이브 배율과 보스 연설까지 곱한 공격력.</summary>
        internal float AttackDamage => data.Damage * power.Damage * rallyDamageScale;

        public void Spawn(in EnemyContext enemyContext) => Spawn(enemyContext, EnemyPower.Normal);

        public void Spawn(in EnemyContext enemyContext, in EnemyPower enemyPower)
        {
            Release();
            Cache();

            context = enemyContext;
            power = enemyPower;
            transform.localScale = Vector3.one * power.Scale;
            health.Died += OnHealthDied;
            health.Damaged += OnDamaged;
            IsHeld = false;
            ClearRally();
            health.ResetTo(data.MaxHealth * power.Health, data.MaxShield * power.Shield, data.ShieldReduction);
            foreach (var weakPoint in weakPoints) weakPoint.ResetState(this, power.Health);
            // 보스가 떨어지는 동안 빈 땅이 맞지 않도록 등장이 끝나면 켠다.
            SetHittable(false);
            mover.Begin(data, context, BodyWidth * 0.5f);
            if (view) view.PlaySpawn(data.SpawnDuration, power.IsElite);

            lastDamageTime = float.NegativeInfinity;
            timer = data.SpawnDuration;
            State = EnemyState.Spawning;
        }

        /// <summary>seconds초 동안 이동 속도를 ratio(0~1)만큼 늦춘다. 다시 부르면 시간이 처음부터 흐른다.</summary>
        public void Slow(float ratio, float seconds) => mover.Slow(ratio, seconds);

        private void Start()
        {
            if (State == EnemyState.Inactive)
                Debug.LogWarning("적은 씬에 직접 놓으면 움직이지도 맞지도 않습니다. EnemySpawner.SpawnAt으로 만들어 주세요.", this);
        }

        private void Update() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            switch (State)
            {
                case EnemyState.Spawning:
                    timer -= deltaTime;
                    if (timer > 0f) break;
                    SetHittable(true);
                    State = EnemyState.Approaching;
                    break;

                case EnemyState.Approaching:
                    if (IsHeld)
                    {
                        if (view) view.SetMoving(false, 0f);
                        break;
                    }
                    if (!Move(deltaTime)) break;
                    if (mover.InAttackPosition) BeginAttack();
                    break;

                case EnemyState.Attacking:
                    if (IsHeld)
                    {
                        if (view) view.SetMoving(false, 0f);
                        break;
                    }
                    if (Move(deltaTime) && attack) attack.Tick(deltaTime);
                    break;

                case EnemyState.Retreating:
                    mover.Flee(deltaTime);
                    TickFinish(deltaTime);
                    break;

                case EnemyState.Dead:
                    TickFinish(deltaTime);
                    break;
            }
        }

        private void OnDisable() => Release();

        /// <summary>보스 연설 동안 공격력과 이동 속도를 올린다. 다음 공격부터 피해가 커진다.</summary>
        internal void Rally(float damageScale, float speedScale)
        {
            if (!IsAlive || data.IsBoss) return;
            rallyDamageScale = Mathf.Max(1f, damageScale);
            mover.SetRallyScale(Mathf.Max(1f, speedScale));
            if (view) view.SetRallied(true);
        }

        /// <summary>연설이 끝나거나 끊기면 원래 힘으로 돌린다.</summary>
        internal void ClearRally()
        {
            rallyDamageScale = 1f;
            if (mover) mover.SetRallyScale(1f);
            if (view) view.SetRallied(false);
        }

        /// <summary>살아 있는 동안 이동과 공격을 멈춘다. 보스가 방패줄을 세울 때 쓴다.</summary>
        internal void Hold(bool value)
        {
            if (!IsAlive) return;
            IsHeld = value;
            if (value && view) view.SetMoving(false, 0f);
        }

        /// <summary>골드 없이 물러나게 한다. 생존 시간이 끝났을 때 스포너가 부른다.</summary>
        internal void Retreat()
        {
            if (!IsAlive) return;
            State = EnemyState.Retreating;
            timer = RetreatTime;
            StopActing();
            SetHittable(false);
            health.Retire();
            if (!view) return;
            view.SetMoving(true, mover.MoveSpeed);
            view.PlayVanish(RetreatTime);
        }

        /// <returns>공격할 플레이어가 없으면 false</returns>
        private bool Move(float deltaTime)
        {
            if (!context.HasTarget)
            {
                State = EnemyState.Celebrating;
                StopActing();
                if (view) view.PlayCheer();
                return false;
            }
            mover.Tick(deltaTime);
            if (view) view.SetMoving(mover.IsMoving, mover.MoveSpeed);
            return true;
        }

        private void BeginAttack()
        {
            State = EnemyState.Attacking;
            if (attack) attack.Begin(new AttackContext(this, AttackDamage, context, view));
        }

        private void OnDamaged(DamageInfo info)
        {
            lastDamageTime = Time.time;
            hitGold = info.GoldMultiplier;
            AddPush(info);
            // 등장 중에는 움직이지 않으므로 넉백이 쌓였다가 한꺼번에 튀지 않게 한다.
            if (State != EnemyState.Spawning) mover.AddKnockback(info.Direction, info.Knockback);
            if (view) view.PlayHit();
            if (info.Part == HitPart.WeakPoint) return;
            EnemyEvents.RaiseBodyHit(new BodyHitInfo(this, info.Amount, info.PointOr(AttachPoint.position),
                health.LastHitAbsorbedByShield, !health.IsAlive, health.LastHitBrokeShield));
        }

        // 산탄처럼 한꺼번에 맞은 힘은 더한다. 넉백이 없는 무기도 피해가 크면 쓰러지는 몸을 날려 보낸다.
        private void AddPush(in DamageInfo info)
        {
            if (hitFrame != Time.frameCount) hitPush = Vector3.zero;
            hitFrame = Time.frameCount;
            hitPush += info.Direction * Mathf.Max(info.Knockback,
                DeathPush * info.Amount / Mathf.Max(1f, health.Max + health.ShieldMax));
        }

        private void OnHealthDied()
        {
            if (!IsAlive) return;

            State = EnemyState.Dead;
            timer = data.DeathDuration;
            StopActing();
            SetHittable(false);
            if (view)
            {
                var height = mover.HeightAboveGround;
                var push = hitPush * (1f - data.KnockbackResistance);
                view.PlayDeath(data.DeathDuration, height + bodyBottom * power.Scale, transform.position.y - height, push);
            }

            var info = new EnemyKilledInfo(Mathf.RoundToInt(Gold * hitGold), transform.position, HeadPosition, data, IsElite);
            Died?.Invoke(this);
            EnemyEvents.RaiseKilled(info);
        }

        private void TickFinish(float deltaTime)
        {
            timer -= deltaTime;
            if (timer <= 0f) Finished?.Invoke(this);
        }

        private void StopActing()
        {
            if (attack) attack.Cancel();
            mover.End();
            foreach (var weakPoint in weakPoints) weakPoint.SetExposed(false);
        }

        private void Release()
        {
            if (State == EnemyState.Inactive) return;

            State = EnemyState.Inactive;
            IsHeld = false;
            ClearRally();
            StopActing();
            health.Died -= OnHealthDied;
            health.Damaged -= OnDamaged;
            context = default;

            var despawned = Despawned;
            Died = null;
            Despawned = null;
            Finished = null;
            despawned?.Invoke(this);
        }

        private void MeasureBody()
        {
            // 정면을 보고 크기가 1일 때를 재고, 정예의 배율은 읽을 때 곱한다.
            var rotation = transform.rotation;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            Physics.SyncTransforms();
            Bounds? bounds = null;
            foreach (var body in bodyColliders)
            {
                if (body.GetComponent<EnemyShield>()) continue;
                var total = bounds ?? body.bounds;
                total.Encapsulate(body.bounds);
                bounds = total;
            }
            transform.rotation = rotation;
            if (bounds is not { } measured) return;
            headHeight = measured.max.y - transform.position.y;
            bodyBottom = measured.min.y - transform.position.y;
            bodyWidth = measured.size.x;
        }

        private void SetHittable(bool value)
        {
            foreach (var body in bodyColliders) body.enabled = value;
            foreach (var weakPoint in weakPoints) weakPoint.SetHittable(value);
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;

            health = GetComponent<EnemyHealth>();
            mover = GetComponent<EnemyMover>();
            attack = GetComponent<EnemyAttack>();
            view = GetComponent<EnemyView>();
            weakPoints = GetComponentsInChildren<EnemyWeakPoint>(true);
            GetComponentsInChildren(true, bodyColliders);
            bodyColliders.RemoveAll(c => c.GetComponent<EnemyWeakPoint>());
            MeasureBody();
        }
    }
}
