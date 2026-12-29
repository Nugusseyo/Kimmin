using System;
using DG.Tweening;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 택배 상자 바리케이드의 모습. 체력에 따라 다섯 묶음을 멀쩡한 것, 찌그러진 것, 부서진 것으로 바꾼다.
    /// 나누는 규칙은 NKT의 CombatHud.SetBaseHealth와 같아서 HUD의 상자 칸과 언제나 짝이 맞는다.
    /// </summary>
    [RequireComponent(typeof(BarricadeHealth))]
    public sealed class BarricadeView : MonoBehaviour
    {
        [Serializable]
        private struct Stack
        {
            public MeshFilter filter;
            public Mesh full;
            public Mesh partial;
            public Mesh broken;
        }

        [Tooltip("플레이어가 볼 때 왼쪽부터")]
        [SerializeField] private Stack[] stacks;
        [SerializeField] private Transform visual;
        [Tooltip("튀는 판지 조각과 포장재")]
        [SerializeField] private ParticleSystem scraps;
        [SerializeField] private ParticleSystem dust;

        private BarricadeHealth health;

        /// <summary>찌그러지거나 부서진 상자가 있는지.</summary>
        public bool IsDamaged => FullStacks < stacks.Length;
        private float Amount => health.Current / health.Max * stacks.Length;
        private int FullStacks => Mathf.FloorToInt(Amount + 0.0001f);

        private void Awake() => health = GetComponent<BarricadeHealth>();

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Repaired += OnRepaired;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Repaired -= OnRepaired;
        }

        /// <summary>찌그러지거나 부서진 상자를 왼쪽부터 count묶음 다시 쌓는다.</summary>
        public void Rebuild(int count)
        {
            var target = Mathf.Min(stacks.Length, FullStacks + count);
            health.Repair((target - Amount) / stacks.Length * health.Max);
        }

        /// <summary>아직 부서지지 않은 상자 가운데 from에서 옆으로 가장 가까운 것의 바닥 위치. 엄폐할 때 쓴다.</summary>
        public Vector3 GetShelter(Vector3 from)
        {
            // 상자는 오른쪽부터 부서지므로 맨 왼쪽 것이 끝까지 남는다.
            var nearest = stacks[0].filter.transform.position;
            for (var i = 1; i < Mathf.CeilToInt(Amount - 0.0001f); i++)
            {
                var position = stacks[i].filter.transform.position;
                if (Mathf.Abs(position.x - from.x) < Mathf.Abs(nearest.x - from.x)) nearest = position;
            }
            return nearest;
        }

        private void OnDamaged()
        {
            Shake();
            UpdateStacks(Crush);
        }

        private void OnRepaired() => UpdateStacks(Restack);

        private void UpdateStacks(Action<MeshFilter, Mesh> change)
        {
            var full = FullStacks;
            var partial = Amount - full > 0.0001f;
            for (var i = 0; i < stacks.Length; i++)
            {
                var next = i < full ? stacks[i].full : i == full && partial ? stacks[i].partial : stacks[i].broken;
                if (stacks[i].filter.sharedMesh != next) change(stacks[i].filter, next);
            }
        }

        // 여럿이 쉬지 않고 때려도 떨림이 매번 처음으로 돌아가지 않게 한다.
        private void Shake()
        {
            if (DOTween.IsTweening(visual)) return;
            visual.DOPunchPosition(new Vector3(0.02f, 0f, -0.05f), 0.25f, 14, 0.5f).SetLink(gameObject);
            visual.DOPunchRotation(new Vector3(-1.5f, 0f, 0f), 0.25f, 12, 0.5f).SetLink(gameObject);
        }

        private void Crush(MeshFilter stack, Mesh next)
        {
            stack.sharedMesh = next;
            stack.transform.DOKill(true);
            stack.transform.DOPunchScale(new Vector3(0.14f, -0.32f, 0.14f), 0.4f, 7, 0.6f).SetLink(gameObject);
            Burst(scraps, stack.transform.position + Vector3.up * 0.55f, 16);
            Burst(dust, stack.transform.position + Vector3.up * 0.3f, 7);
        }

        private void Restack(MeshFilter stack, Mesh next)
        {
            stack.sharedMesh = next;
            stack.transform.DOKill(true);
            stack.transform.DOScale(stack.transform.localScale, 0.4f).From(0f).SetEase(Ease.OutBack).SetLink(gameObject);
            Burst(dust, stack.transform.position + Vector3.up * 0.3f, 7);
        }

        private static void Burst(ParticleSystem effect, Vector3 position, int count)
        {
            effect.transform.position = position;
            effect.Emit(count);
        }
    }
}
