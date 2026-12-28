using System;
using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    public enum EnemyState { Inactive, Spawning, Approaching, Attacking, Dead }

    /// <summary>적의 상태만 조율한다. 체력, 이동, 공격, 연출은 각 컴포넌트가 맡는다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth), typeof(EnemyMover))]
    public sealed class Enemy : MonoBehaviour
    {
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
        /// <summary>사망 연출이 끝나 풀에 반납해도 될 때 스포너에 알린다.</summary>
        internal event Action<Enemy> DeathFinished;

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
        public bool IsAlive => State != EnemyState.Inactive && State != EnemyState.Dead;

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
            SetBodyHittable(true);
            mover.Begin(data, context.TargetPoint, context.Slots);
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
                    if (timer <= 0f) State = EnemyState.Approaching;
                    break;

                case EnemyState.Approaching:
                    Move(deltaTime);
                    if (mover.InAttackPosition) BeginAttack();
                    break;

                case EnemyState.Attacking:
                    Move(deltaTime);
                    if (attack) attack.Tick(deltaTime);
                    break;

                case EnemyState.Dead:
                    timer -= deltaTime;
                    if (timer <= 0f) DeathFinished?.Invoke(this);
                    break;
            }
        }

        private void OnDisable() => Release();

        private void Move(float deltaTime)
        {
            mover.Tick(deltaTime);
            if (view) view.SetMoving(mover.IsMoving);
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
            mover.AddKnockback(info.Direction, info.Knockback);
            if (view) view.PlayHit();
            if (!info.IsWeakPoint)
                EnemyEvents.RaiseBodyHit(new BodyHitInfo(info.Amount,
                    info.Point == default ? AttachPoint.position : info.Point));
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
            DeathFinished = null;
            despawned?.Invoke(this);
        }

        private void MeasureBody()
        {
            if (bodyColliders.Count == 0) return;
            // 방금 옮긴 위치가 콜라이더에 반영돼야 bounds가 맞는다.
            Physics.SyncTransforms();
            var bounds = bodyColliders[0].bounds;
            foreach (var body in bodyColliders) bounds.Encapsulate(body.bounds);
            headHeight = bounds.max.y - transform.position.y;
            bodyBottom = bounds.min.y - transform.position.y;
            BodyWidth = bounds.size.x;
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
