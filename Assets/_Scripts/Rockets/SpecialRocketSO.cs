using UnityEngine;

[CreateAssetMenu(menuName = "Game/Rockets/Special Rocket Definition", fileName = "SpecialRocketDefinition")]
public class SpecialRocketSO : ScriptableObject
{
    [SerializeField] private string _displayName;
    [SerializeField] private TNTRocket _rocketPrefab;
    [SerializeField, Range(0f, 1f)] private float _baseSpawnChance = 0.1f;
    [SerializeField] private float _baseDamageMultiplier = 1.5f;

    private float _bonusSpawnChance;
    private float _bonusDamageMultiplier;

    public string DisplayName => _displayName;
    public TNTRocket RocketPrefab => _rocketPrefab;
    public float SpawnChance => Mathf.Clamp01(_baseSpawnChance + _bonusSpawnChance);
    public float DamageMultiplier => _baseDamageMultiplier + _bonusDamageMultiplier;

    public void UpgradeSpawnChance(float amount) => _bonusSpawnChance += amount;
    public void UpgradeDamageMultiplier(float amount) => _bonusDamageMultiplier += amount;

    public void ResetUpgrades()
    {
        _bonusSpawnChance = 0f;
        _bonusDamageMultiplier = 0f;
    }
}
