using UnityEngine;

namespace JCJ
{
    /// <summary>공격 방식의 기반. 새 공격은 이 클래스를 상속해 추가한다.</summary>
    [DisallowMultipleComponent]
    public abstract class EnemyAttack : MonoBehaviour
    {
        /// <summary>공격 위치에 도착했을 때 한 번 호출된다.</summary>
        public abstract void Begin(in AttackContext context);
        public abstract void Tick(float deltaTime);
        /// <summary>사망하거나 사라질 때 호출된다. 여러 번 호출돼도 안전해야 한다.</summary>
        public abstract void Cancel();
    }
}
