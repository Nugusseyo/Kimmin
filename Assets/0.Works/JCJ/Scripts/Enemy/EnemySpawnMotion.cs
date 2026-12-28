using UnityEngine;

namespace JCJ
{
    /// <summary>기본 등장(커지기) 대신 쓸 연출. 상속한 컴포넌트를 적에 붙이면 EnemyView가 사용한다.</summary>
    public abstract class EnemySpawnMotion : MonoBehaviour
    {
        /// <param name="visual">움직일 외형. 끝나면 원래 자세로 돌아와 있어야 한다.</param>
        public abstract void Play(Transform visual, float duration);
        /// <summary>중간에 사라질 때 호출된다. 여러 번 호출돼도 안전해야 한다.</summary>
        public abstract void Stop();
    }
}
