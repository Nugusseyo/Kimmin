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
        private float damageMultiplier;
        private float headHeight = 1.5f;
        private float bodyBottom;
        private float lastDamageTime;
        private float timer;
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
        public Vector3 HeadPosition => transform.position + Vector3.up * headHeight;
        public float BodyWidth { get; private set; } = 1f;
        /// <summary>한동안 맞지 않다가 다시 맞기 직전의 체력 비율. 체력바 잔상의 시작점.</summary>
        internal float RatioBeforeHit { get; private set; }
        internal bool DamagedRecently => Time.time - lastDamageTime < 0.5f;
        public Transform AttachPoint => attachPoint ? attachPoint : transform;
        public bool IsAlive => State is EnemyState.Spawning or EnemyState.Approaching
            or EnemyState.Attacking or EnemyState.Celebrating;

        public void Spawn(in EnemyContext enemyContext, float healthMultiplier = 1f, float damageMul = 1f)
        {
            Release();
            Cache();

            context = enemyContext;
            damageMultiplier = damageMul;
            health.Died += OnHealthDied;
            health.Damaged += OnDamaged;
            health.ResetTo(data.MaxHealth * healthMultiplier);
            foreach (var weakPoint in weakPoints) weakPoint.ResetState(health);
            // 보스가 떨어지는 동안 빈 땅이 맞지 않도록 등장이 끝나면 켠다.
            SetBodyHittable(false);
            mover.Begin(data, context, BodyWidth * 0.5f);
            if (view) view.PlaySpawn(data.SpawnDuration);

            lastDamageTime = float.NegativeInfinity;
            timer = data.SpawnDuration;
            State = EnemyState.Spawning;
        }

        private void Update() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            switch (State)
            {
                case EnemyState.Spawning:
                    timer -= deltaTime;
                    if (timer > 0f) break;
                    SetBodyHittable(true);
                    State = EnemyState.Approaching;
                    break;

                case EnemyState.Approaching:
                    if (!Move(deltaTime)) break;
                    if (mover.InAttackPosition) BeginAttack();
                    break;

                case EnemyState.Attacking:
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

        /// <summary>골드 없이 물러나게 한다. 생존 시간이 끝났을 때 스포너가 부른다.</summary>
        internal void Retreat()
        {
            if (!IsAlive) return;
            State = EnemyState.Retreating;
            timer = RetreatTime;
            StopActing();
            SetBodyHittable(false);
            if (!view) return;
            view.SetMoving(true, data.MoveSpeed);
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
            if (view) view.SetMoving(mover.IsMoving, data.MoveSpeed);
            return true;
        }

        private void BeginAttack()
        {
            State = EnemyState.Attacking;
            if (attack) attack.Begin(new AttackContext(data, data.Damage * damageMultiplier, context, health, view));
        }

        private void OnDamaged(DamageInfo info)
        {
            if (!DamagedRecently) RatioBeforeHit = Mathf.Clamp01((health.Current + info.Amount) / health.Max);
            lastDamageTime = Time.time;
            // 등장 중에는 움직이지 않으므로 넉백이 쌓였다가 한꺼번에 튀지 않게 한다.
            if (State != EnemyState.Spawning) mover.AddKnockback(info.Direction, info.Knockback);
            if (view) view.PlayHit();
            if (info.Part == HitPart.WeakPoint) return;
            EnemyEvents.RaiseBodyHit(new BodyHitInfo(this, info.Amount, info.PointOr(AttachPoint.position),
                info.Part == HitPart.Shield, !health.IsAlive));
        }

        private void OnHealthDied()
        {
            if (!IsAlive) return;

            State = EnemyState.Dead;
            timer = data.DeathDuration;
            StopActing();
            SetBodyHittable(false);
            if (view)
            {
                var height = mover.HeightAboveGround;
                view.PlayDeath(data.DeathDuration, height + bodyBottom, transform.position.y - height);
            }

            var info = new EnemyKilledInfo(data.Gold, transform.position, data);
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
            // 방금 옮긴 위치가 콜라이더에 반영돼야 bounds가 맞는다.
            Physics.SyncTransforms();
            Bounds? bounds = null;
            foreach (var body in bodyColliders)
            {
                if (body.GetComponent<EnemyShield>()) continue;
                var total = bounds ?? body.bounds;
                total.Encapsulate(body.bounds);
                bounds = total;
            }
            if (bounds is not { } measured) return;
            headHeight = measured.max.y - transform.position.y;
            bodyBottom = measured.min.y - transform.position.y;
            BodyWidth = measured.size.x;
        }

        private void SetBodyHittable(bool value)
        {
            foreach (var body in bodyColliders) body.enabled = value;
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
