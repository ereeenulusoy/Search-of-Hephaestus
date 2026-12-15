using System.Collections.Generic;
using UnityEngine;

public sealed class ObjectPool : MonoBehaviour
{
    public static ObjectPool instance { get; private set; }
    [SerializeField, Min(0)] private int poolSize = 30;
    private readonly Dictionary<GameObject, Queue<PooledObject>> pools = new();
    private Transform storage;

    private void Awake()
    {
        if (instance && instance != this) { Destroy(this); return; }
        instance = this;
        storage = new GameObject("Inactive").transform;
        storage.SetParent(transform, false);
        storage.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private PooledObject Create(GameObject prefab)
    {
        var go = Instantiate(prefab, storage);
        go.SetActive(false);
        if (!go.TryGetComponent(out PooledObject item)) item = go.AddComponent<PooledObject>();
        item.Initialize(this, prefab);
        return item;
    }

    public GameObject GetObject(GameObject prefab, Transform target)
    {
        if (!pools.TryGetValue(prefab, out var queue))
        {
            pools.Add(prefab, queue = new Queue<PooledObject>());
            for (int i = 0; i < poolSize; ++i) queue.Enqueue(Create(prefab));
        }

        PooledObject item = null;
        while (!item && queue.Count > 0) item = queue.Dequeue();
        if (!item) item = Create(prefab);
        item.Take(target);
        return item.gameObject;
    }

    public void ReturnObject(GameObject go, float delay = 0)
    {
        if (go && go.TryGetComponent(out PooledObject item) && item.Owner == this)
            item.Release(delay);
    }

    internal void Store(PooledObject item)
    {
        item.gameObject.SetActive(false);
        item.transform.SetParent(storage, false);
        pools[item.Prefab].Enqueue(item);
    }
}
