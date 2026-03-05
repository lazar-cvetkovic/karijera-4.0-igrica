using UnityEngine;

public sealed class PooledObject : MonoBehaviour
{
    [SerializeField] private GameObject _prefabReference;
    [SerializeField] private bool _isInPool;

    public GameObject PrefabReference => _prefabReference;

    public bool IsInPool
    {
        get => _isInPool;
        set => _isInPool = value;
    }

    public void Initialize(GameObject prefabReference)
    {
        _prefabReference = prefabReference;
    }
}