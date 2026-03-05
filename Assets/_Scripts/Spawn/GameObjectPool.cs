using System.Collections.Generic;
using UnityEngine;

public sealed class GameObjectPool : Singleton<GameObjectPool>
{
    private readonly Dictionary<int, Queue<GameObject>> _available =
        new();

    private Transform _poolRoot;

    private void Awake()
    {
        base.Awake();
        
        if (_poolRoot == null)
        {
            GameObject rootObject = new GameObject("PoolRoot");
            _poolRoot = rootObject.transform;
            _poolRoot.SetParent(transform, false);
        }
    }

    public void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0)
        {
            return;
        }

        int key = prefab.GetInstanceID();
        Queue<GameObject> queue = GetOrCreateQueue(key);
        int toCreate = Mathf.Max(0, count - queue.Count);

        for (int i = 0; i < toCreate; i++)
        {
            GameObject instance = CreateInstance(prefab);
            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);

            PooledObject pooledObject = instance.GetComponent<PooledObject>();
            pooledObject.IsInPool = true;
            queue.Enqueue(instance);
        }
    }

    public T Get<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component
    {
        if (prefab == null)
        {
            return null;
        }

        GameObject instance = Get(prefab.gameObject, position, rotation, parent);
        if (instance == null)
        {
            return null;
        }

        return instance.GetComponent<T>();
    }

    public RectTransform Get(RectTransform prefab, Transform parent = null)
    {
        if (prefab == null)
        {
            return null;
        }

        GameObject instance = Get(prefab.gameObject, Vector3.zero, Quaternion.identity, parent);
        return instance != null ? instance.GetComponent<RectTransform>() : null;
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null)
        {
            return null;
        }

        int key = prefab.GetInstanceID();
        Queue<GameObject> queue = GetOrCreateQueue(key);

        GameObject instance = null;
        while (queue.Count > 0 && instance == null)
        {
            instance = queue.Dequeue();
        }

        if (instance == null)
        {
            Debug.LogWarning($"Pool exhausted for prefab '{prefab.name}'. Increase prewarm size.");
            return null;
        }

        Transform instanceTransform = instance.transform;
        if (parent != null)
        {
            instanceTransform.SetParent(parent, false);
        }
        else
        {
            instanceTransform.SetParent(null, true);
        }

        instanceTransform.SetPositionAndRotation(position, rotation);

        PooledObject pooledObject = instance.GetComponent<PooledObject>();
        pooledObject.IsInPool = false;

        instance.SetActive(true);
        return instance;
    }

    public void Release(GameObject instance)
    {
        if (instance == null)
        {
            return;
        }

        PooledObject pooledObject = instance.GetComponent<PooledObject>();
        if (pooledObject == null || pooledObject.PrefabReference == null)
        {
            instance.SetActive(false);
            return;
        }

        if (pooledObject.IsInPool)
        {
            return;
        }

        int key = pooledObject.PrefabReference.GetInstanceID();
        Queue<GameObject> queue = GetOrCreateQueue(key);

        pooledObject.IsInPool = true;
        instance.SetActive(false);
        instance.transform.SetParent(_poolRoot, false);
        queue.Enqueue(instance);
    }

    private Queue<GameObject> GetOrCreateQueue(int key)
    {
        if (!_available.TryGetValue(key, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            _available.Add(key, queue);
        }

        return queue;
    }

    private static GameObject CreateInstance(GameObject prefab)
    {
        GameObject instance = Instantiate(prefab);

        PooledObject pooledObject = instance.GetComponent<PooledObject>();
        if (pooledObject == null)
        {
            pooledObject = instance.AddComponent<PooledObject>();
        }

        pooledObject.Initialize(prefab);
        pooledObject.IsInPool = false;

        return instance;
    }
}