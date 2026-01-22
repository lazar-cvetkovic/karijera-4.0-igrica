using UnityEngine;

public abstract class Block : MonoBehaviour
{
    [Header("Spawning")]
    [SerializeField, Range(0f, 1f)] float _spawnProbability = 0.1f;

    public float SpawnProbability => _spawnProbability;

    public void Explode()
    {
        GiveResource();
        Destroy(gameObject);
    }

    protected abstract void GiveResource();
}