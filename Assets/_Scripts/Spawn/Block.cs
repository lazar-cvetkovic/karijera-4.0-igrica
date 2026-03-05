using UnityEngine;

public abstract class Block : MonoBehaviour
{
    [Header("Spawning")]
    [SerializeField, Range(0f, 1f)] float _spawnProbability = 0.1f;

    public float SpawnProbability => _spawnProbability;
    public virtual bool CanBeDestroyed => true;
    public virtual ResourceType ResourceType => ResourceType.None;

    public void Explode()
    {
        Explode(transform.position, 0f);
    }

    public void Explode(Vector3 hitPosition)
    {
        Explode(hitPosition, 0f);
    }

    public void Explode(Vector3 hitPosition, float hitRadius)
    {
        if (!CanBeDestroyed)
        {
            return;
        }

        if (ResourceType != ResourceType.None)
        {
            CurrencyFlyAnimation.Instance?.Play(ResourceType, transform.position);
        }

        GiveResource();
        GameObjectPool.Instance.Release(gameObject);
    }

    protected abstract void GiveResource();
}
