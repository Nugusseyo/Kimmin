using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace JCJ
{
    /// <summary>프리팹별 ObjectPool 묶음. 중복 반납은 무시하고 Dispose에서 모두 정리한다.</summary>
    public sealed class PrefabPool<T> : IDisposable where T : Component
    {
        private readonly Dictionary<T, ObjectPool<T>> pools = new Dictionary<T, ObjectPool<T>>();
        private readonly Dictionary<T, ObjectPool<T>> active = new Dictionary<T, ObjectPool<T>>();
        private readonly List<T> buffer = new List<T>();
        private readonly Transform parent;
        private readonly int maxPooled;

        public PrefabPool(Transform parent, int maxPooled)
        {
            this.parent = parent;
            this.maxPooled = maxPooled;
        }

        public int ActiveCount => active.Count;
        public Dictionary<T, ObjectPool<T>>.KeyCollection Active => active.Keys;

        /// <summary>전투 중에 처음 만들며 끊기지 않도록 미리 만들어 둔다.</summary>
        public void Prewarm(T prefab, int count)
        {
            var pool = PoolOf(prefab);
            for (var i = 0; i < count; i++) buffer.Add(pool.Get());
            foreach (var instance in buffer) pool.Release(instance);
            buffer.Clear();
        }

        public T Get(T prefab, Vector3 position, Quaternion rotation)
        {
            var pool = PoolOf(prefab);
            var instance = pool.Get();
            active.Add(instance, pool);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.gameObject.SetActive(true);
            return instance;
        }

        public void Release(T instance)
        {
            if (active.Remove(instance, out var pool)) pool.Release(instance);
        }

        public void ReleaseAll()
        {
            buffer.Clear();
            buffer.AddRange(active.Keys);
            foreach (var instance in buffer) Release(instance);
            buffer.Clear();
        }

        public void Dispose()
        {
            foreach (var instance in active.Keys) Destroy(instance);
            active.Clear();
            foreach (var pool in pools.Values) pool.Dispose();
            pools.Clear();
        }

        private ObjectPool<T> PoolOf(T prefab)
        {
            if (pools.TryGetValue(prefab, out var pool)) return pool;
            pool = new ObjectPool<T>(
                () => Object.Instantiate(prefab, parent),
                actionOnRelease: item => item.gameObject.SetActive(false),
                actionOnDestroy: Destroy,
                defaultCapacity: 8,
                maxSize: maxPooled);
            pools.Add(prefab, pool);
            return pool;
        }

        private static void Destroy(T instance)
        {
            if (instance) Object.Destroy(instance.gameObject);
        }
    }
}
