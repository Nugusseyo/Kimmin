using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>적의 쉴드가 다 깨지는 순간 방패를 유리 조각으로 부숴 없앤다. 무엇으로 깨도 같다. 씬에 하나만 둔다.</summary>
    public class ShieldShatter : MonoBehaviour
    {
        [Tooltip("흩어지는 유리 조각. 나오는 위치와 범위는 방패에 맞춰지고, 다 흩어지면 스스로 사라진다")]
        [SerializeField] private ParticleSystem shardsPrefab;
        [Tooltip("깨지는 순간 나는 소리. 비워 두면 나지 않는다")]
        [SerializeField] private AudioClip sound;

        private void OnEnable()
        {
            EnemyEvents.BodyHit += HandleBodyHit;
            EnemyEvents.Spawned += HandleSpawned;
        }

        private void OnDisable()
        {
            EnemyEvents.BodyHit -= HandleBodyHit;
            EnemyEvents.Spawned -= HandleSpawned;
        }

        private void HandleBodyHit(BodyHitInfo info)
        {
            if (!info.ShieldBroken) return;

            var shield = info.Enemy.GetComponentInChildren<EnemyShield>();
            if (shield == null) return;

            Scatter(shield.GetComponent<Renderer>());
            if (sound != null) AudioSource.PlayClipAtPoint(sound, shield.transform.position);
            shield.gameObject.SetActive(false);
        }

        // 적은 풀에서 다시 쓰이므로, 다시 나타날 때 방패를 돌려준다.
        private void HandleSpawned(EnemySpawnedInfo info)
        {
            var shield = info.Enemy.GetComponentInChildren<EnemyShield>(true);
            if (shield != null) shield.gameObject.SetActive(true);
        }

        private void Scatter(Renderer shield)
        {
            Transform model = shield.transform;
            Bounds bounds = shield.localBounds;
            ParticleSystem shards = Instantiate(shardsPrefab, model.TransformPoint(bounds.center), model.rotation);

            ParticleSystem.ShapeModule shape = shards.shape;
            shape.scale = Vector3.Scale(bounds.size, model.lossyScale);
        }
    }
}
