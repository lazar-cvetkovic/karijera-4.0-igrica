using UnityEngine;

[CreateAssetMenu(menuName = "Game/Block Definition", fileName = "BlockDefinition")]
public class BlockSO : ScriptableObject
{
    [SerializeField] private ResourceType _resourceType = ResourceType.None;
    [SerializeField] private float _maxHealth = 1f;
    [SerializeField] private int _resourceAmount = 1;
    [SerializeField, Range(0f, 1f)] private float _spawnProbability = 0.1f;

    public ResourceType ResourceType => _resourceType;
    public float MaxHealth => _maxHealth;
    public int ResourceAmount => _resourceAmount;
    public float SpawnProbability => _spawnProbability;
}
