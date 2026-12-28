using UnityEngine;

namespace JCJ
{
    /// <summary>날던 적이 격추되어 땅에 부딪히는 자리에 이는 먼지. 붙여 두면 EnemyView가 떨어진 순간 뿌린다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class CrashDust : MonoBehaviour
    {
        internal void Play(Vector3 position)
        {
            transform.position = position;
            GetComponent<ParticleSystem>().Play();
        }
    }
}
