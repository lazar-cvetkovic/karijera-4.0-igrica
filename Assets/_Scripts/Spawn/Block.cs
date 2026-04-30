using UnityEngine;
using UnityEngine.Serialization;

public class Block : MonoBehaviour
{
    [Header("Definition")]
    [SerializeField] private BlockSO _so;

    private float _currentHealth;

    public float SpawnProbability => _so != null ? _so.SpawnProbability : 0.1f;
    public virtual bool CanBeDestroyed => true;
    public ResourceType ResourceType => _so != null ? _so.ResourceType : ResourceType.None;
    public float MaxHealth => _so != null ? _so.MaxHealth : 1f;

    private void OnEnable()
    {
        float multiplier = PlayerStatsManager.Instance != null
            ? PlayerStatsManager.Instance.BlockHealthMultiplier
            : 1f;
        _currentHealth = Mathf.Max(0.05f, MaxHealth * multiplier);
    }

    public void TakeDamage(float damage, Vector3 hitPosition)
    {
        if (!CanBeDestroyed)
            return;

        _currentHealth -= damage;

        if (_currentHealth <= 0f)
        {
            Die(hitPosition);
        }
    }

    private void Die(Vector3 hitPosition)
    {
        if (ResourceType != ResourceType.None)
        {
            CurrencyFlyAnimation.Instance?.Play(ResourceType, transform.position);
        }

        GiveResource();
        GameObjectPool.Instance.Release(gameObject);
    }

    protected virtual void GiveResource()
    {
        if (_so == null || ResourceType == ResourceType.None)
            return;

        int amount = _so.ResourceAmount;

        if (PlayerStatsManager.Instance != null)
        {
            float doubleChance = PlayerStatsManager.Instance.GetDoubleResourceChance(ResourceType);
            if (doubleChance > 0f && Random.value < doubleChance)
            {
                amount *= 2;
            }
        }

        ResourceManager.Instance.AddResource(ResourceType, amount);
    }
}
