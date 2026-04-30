using System.Collections.Generic;
using UnityEngine;

public class PlayerStatsManager : SingletonPersistent<PlayerStatsManager>
{
    [Header("Base Values")]
    [SerializeField] private int _baseMaxAmmo = 20;
    [SerializeField] private float _baseRocketDamage = 1f;
    [SerializeField] private float _baseExplosionRadius = 2.5f;
    [SerializeField] private float _baseCritChance = 0f;
    [SerializeField] private float _baseCritMultiplier = 2f;

    private int _bonusAmmo;
    private float _bonusDamage;
    private float _bonusRadius;
    private float _bonusCritChance;
    private float _bonusCritMultiplier;
    private float _multiRocketChance;
    private float _ammoRefundChance;
    private float _blockHealthMultiplier;

    private readonly Dictionary<ResourceType, float> _doubleResourceChance = new();
    private readonly Dictionary<ResourceType, int> _startingResources = new();
    private readonly List<SpecialRocketSO> _unlockedSpecialRockets = new();

    public int MaxAmmo => _baseMaxAmmo + _bonusAmmo;
    public float RocketDamage => _baseRocketDamage + _bonusDamage;
    public float ExplosionRadius => _baseExplosionRadius + _bonusRadius;
    public float CritChance => Mathf.Clamp01(_baseCritChance + _bonusCritChance);
    public float CritMultiplier => _baseCritMultiplier + _bonusCritMultiplier;
    public float MultiRocketChance => Mathf.Clamp01(_multiRocketChance);
    public float AmmoRefundChance => Mathf.Clamp01(_ammoRefundChance);
    public float BlockHealthMultiplier => Mathf.Max(0.05f, 1f + _blockHealthMultiplier);
    public IReadOnlyList<SpecialRocketSO> UnlockedSpecialRockets => _unlockedSpecialRockets;

    public int CurrentAmmo { get; private set; }

    public void ResetForNewGame()
    {
        CurrentAmmo = MaxAmmo;
        GameEvents.RaiseAmmoChanged(CurrentAmmo);
    }

    public bool TryConsumeAmmo()
    {
        if (CurrentAmmo <= 0)
            return false;

        if (AmmoRefundChance > 0f && Random.value < AmmoRefundChance)
        {
            // Refunded — do not consume.
            GameEvents.RaiseAmmoChanged(CurrentAmmo);
            return true;
        }

        CurrentAmmo--;
        GameEvents.RaiseAmmoChanged(CurrentAmmo);
        return true;
    }

    public void AddBonusAmmo(int amount) => _bonusAmmo += amount;
    public void AddBonusDamage(float amount) => _bonusDamage += amount;
    public void AddBonusRadius(float amount) => _bonusRadius += amount;
    public void AddBonusCritChance(float amount) => _bonusCritChance += amount;
    public void AddBonusCritMultiplier(float amount) => _bonusCritMultiplier += amount;
    public void AddMultiRocketChance(float amount) => _multiRocketChance += amount;
    public void AddAmmoRefundChance(float amount) => _ammoRefundChance += amount;
    public void AddBlockHealthMultiplier(float fraction) => _blockHealthMultiplier += fraction;

    public void SetDoubleResourceChance(ResourceType type, float chance)
    {
        _doubleResourceChance[type] = Mathf.Clamp01(chance);
    }

    public float GetDoubleResourceChance(ResourceType type)
    {
        return _doubleResourceChance.TryGetValue(type, out float chance) ? chance : 0f;
    }

    public void AddStartingResource(ResourceType type, int amount)
    {
        if (type == ResourceType.None) return;
        _startingResources[type] = (_startingResources.TryGetValue(type, out int current) ? current : 0) + amount;
    }

    public void GrantStartingResources()
    {
        if (ResourceManager.Instance == null) return;

        foreach (var kvp in _startingResources)
        {
            if (kvp.Value > 0)
                ResourceManager.Instance.AddResource(kvp.Key, kvp.Value);
        }
    }

    public void UnlockSpecialRocket(SpecialRocketSO so)
    {
        if (!_unlockedSpecialRockets.Contains(so))
        {
            _unlockedSpecialRockets.Add(so);
        }
    }
}
