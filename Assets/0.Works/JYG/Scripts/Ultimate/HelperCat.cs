using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using JYG.Items;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JYG.Weapons
{
    /// <summary>
    /// 플레이어 곁에서 함께 싸우는 길고양이. 정해진 간격마다 제자리에서 뛰어올라 쏜다.
    /// 보스의 열린 약점, 날아오는 투사체, 약점이 열린 적, 가장 가까운 적의 순서로 노린다.
    /// </summary>
    public class HelperCat : MonoBehaviour
    {
        // 쏠 적이 없을 때 다시 찾아볼 때까지의 시간(초).
        private const float SearchInterval = 0.1f;

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int FireState = Animator.StringToHash("Fire");
        private static readonly int LoadedParam = Animator.StringToHash("Loaded");
        private static readonly int FireSpeedParam = Animator.StringToHash("FireSpeed");

        /// <summary>어느 길고양이든 쏠 때마다 발생한다.</summary>
        public static event Action Fired;

        [SerializeField] private Animator animator;
        [SerializeField] private Renderer body;
        [Tooltip("몸의 재질 가운데 털 무늬가 들어가는 칸")]
        [SerializeField, Min(0)] private int coatSlot;
        [SerializeField] private Transform firePoint;
        [SerializeField] private Tracer tracerPrefab;

        [Header("움직임")]
        [Tooltip("쏠 때 뛰어오르는 높이(m). 바리케이드 너머가 보일 만큼 뛴다")]
        [SerializeField, Min(0f)] private float jumpHeight = 0.8f;
        [Tooltip("쏠 때 뛰어올랐다가 내려오는 시간(초). 가장 높이 올랐을 때 쏜다")]
        [SerializeField, Min(0.01f)] private float jumpTime = 0.45f;
        [Tooltip("뛰어 들어오는 곳과 나가는 곳. 서는 자리를 기준으로 한 바깥쪽과 뒤쪽 거리(m)")]
        [SerializeField] private Vector2 entrance = new(3f, 1.5f);
        [Tooltip("뛰어 들어오거나 나가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float entranceTime = 0.5f;
        [Tooltip("적을 바라보며 도는 빠르기. 클수록 빨리 돈다")]
        [SerializeField, Min(0f)] private float turnSpeed = 10f;

        private Vector3 _spot;
        private float _damage;
        private float _fireInterval;
        private CatSquadDataSO _data;
        private bool _isLeaving;
        private AimTarget _target;
        private float _targetRatio;

        public Material Coat { get; private set; }

        /// <summary>화면 밖에서 뛰어 들어와 자리를 잡고 싸우기 시작한다.</summary>
        /// <param name="spot">부모를 기준으로 서는 자리</param>
        /// <param name="fireInterval">쏘는 간격(초)</param>
        /// <param name="fireDelay">자리를 잡고 나서 처음 쏠 때까지의 시간(초)</param>
        public void Join(Vector3 spot, Material coat, CatSquadDataSO data, float damage, float fireInterval, float fireDelay)
        {
            _spot = spot;
            _damage = damage;
            _fireInterval = fireInterval;
            _data = data;
            SetCoat(coat);
            animator.SetBool(LoadedParam, true);
            animator.SetFloat(FireSpeedParam, 1f);
            // 여러 마리가 똑같이 움직이지 않도록 저마다 다른 때부터 재생한다.
            animator.Play(IdleState, 0, Random.value);

            LiveAsync(fireDelay, destroyCancellationToken).Forget();
        }

        /// <summary>몸이 커지고 그만큼 세게 쏜다.</summary>
        public void Grow(float scale, float damageRatio)
        {
            transform.localScale *= scale;
            _damage *= damageRatio;
        }

        /// <summary>하던 일을 마치고 화면 밖으로 뛰어나가 사라진다.</summary>
        public void Leave() => _isLeaving = true;

        private void SetCoat(Material coat)
        {
            Coat = coat;
            Material[] materials = body.sharedMaterials;
            materials[coatSlot] = coat;
            body.sharedMaterials = materials;
        }

        private async UniTaskVoid LiveAsync(float fireDelay, CancellationToken token)
        {
            Vector3 outside = _spot + new Vector3(Mathf.Sign(_spot.x) * entrance.x, 0f, -entrance.y);
            transform.localRotation = Quaternion.LookRotation(_spot - outside);
            await JumpAsync(outside, _spot, entranceTime, token);

            float wait = fireDelay;
            while (!_isLeaving)
            {
                wait -= Time.deltaTime;
                if (wait <= 0f)
                {
                    FindTarget();
                    wait = _target.IsValid ? _fireInterval - jumpTime : SearchInterval;
                    if (_target.IsValid) await ShootJumpAsync(token);
                }

                TurnToTarget();
                await UniTask.Yield(token);
            }

            transform.localRotation = Quaternion.LookRotation(outside - _spot);
            await JumpAsync(_spot, outside, entranceTime, token);
            Destroy(gameObject);
        }

        // 가장 높이 올라 바리케이드 너머가 보일 때 쏜다.
        private async UniTask ShootJumpAsync(CancellationToken token)
        {
            bool hasShot = false;
            for (float elapsed = 0f; elapsed < jumpTime; elapsed += Time.deltaTime)
            {
                transform.localPosition = _spot + GetJumpOffset(elapsed / jumpTime);
                TurnToTarget();

                if (!hasShot && elapsed >= jumpTime * 0.5f)
                {
                    hasShot = true;
                    Shoot();
                }

                await UniTask.Yield(token);
            }

            transform.localPosition = _spot;
        }

        private async UniTask JumpAsync(Vector3 from, Vector3 to, float duration, CancellationToken token)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / duration;
                transform.localPosition = Vector3.Lerp(from, to, progress) + GetJumpOffset(progress);
                await UniTask.Yield(token);
            }

            transform.localPosition = to;
        }

        private Vector3 GetJumpOffset(float progress) => Vector3.up * (4f * jumpHeight * progress * (1f - progress));

        private void Shoot()
        {
            // 뛰어오르는 사이에 쓰러졌을 수 있으므로 다시 고른다.
            FindTarget();
            if (!_target.IsValid) return;

            Vector3 point = _target.Position;
            Vector3 start = firePoint.position;
            _target.TakeDamage(new DamageInfo(_damage * _targetRatio, point, point - start));

            Instantiate(tracerPrefab).Init(start, point);
            animator.CrossFadeInFixedTime(FireState, 0.03f, 0, 0f);
            Fired?.Invoke();
        }

        private void FindTarget()
        {
            Vector3 position = transform.position;
            if (TryFindEnemy(enemy => enemy.Data.IsBoss && GetOpenWeakPoint(enemy) != null, out Enemy boss))
            {
                SetTarget(GetOpenWeakPoint(boss), _data.BossWeakPointRatio);
                return;
            }

            EnemyProjectile projectile = EnemyQuery.FindNearestProjectile(position, _data.ProjectileRange);
            if (projectile != null)
            {
                SetTarget(projectile, _data.ProjectileRatio);
                return;
            }

            if (TryFindEnemy(enemy => GetOpenWeakPoint(enemy) != null, out Enemy weak)) SetTarget(GetOpenWeakPoint(weak), 1f);
            else if (TryFindEnemy(_ => true, out Enemy nearest))
            {
                _target = new AimTarget(nearest.Health, nearest.AttachPoint, nearest.AttachPoint.position);
                _targetRatio = 1f;
            }
            else _target = default;
        }

        private void SetTarget<T>(T target, float ratio) where T : Component, IDamageable
        {
            _target = new AimTarget(target, target.transform, target.transform.position);
            _targetRatio = ratio;
        }

        private bool TryFindEnemy(Predicate<Enemy> condition, out Enemy found)
        {
            List<Enemy> enemies = EnemyQuery.FindNearest(transform.position, 1, condition);
            found = enemies.Count > 0 ? enemies[0] : null;
            return found != null;
        }

        private static EnemyWeakPoint GetOpenWeakPoint(Enemy enemy)
        {
            foreach (EnemyWeakPoint weakPoint in enemy.WeakPoints)
                if (weakPoint.IsAlive) return weakPoint;

            return null;
        }

        // 노리는 적이 없으면 플레이어의 앞쪽을 본다.
        private void TurnToTarget()
        {
            Vector3 direction = _target.IsValid ? _target.Position - transform.position : transform.parent.forward;
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (direction == Vector3.zero) return;

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction),
                1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        }
    }
}
