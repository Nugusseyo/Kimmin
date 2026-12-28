using System.Collections.Generic;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>
    /// 맞은 기록을 남기는 플레이어나 엄폐물.
    /// 에디터 전용 어셈블리의 컴포넌트는 붙일 수 없어 테스트와 다른 어셈블리에 둔다.
    /// </summary>
    public sealed class FakeHealth : MonoBehaviour, IDamageable
    {
        public float health;

        public List<DamageInfo> Hits { get; } = new List<DamageInfo>();
        public bool IsAlive => health > 0f;

        public void TakeDamage(in DamageInfo info)
        {
            Hits.Add(info);
            health -= info.Amount;
        }
    }
}
