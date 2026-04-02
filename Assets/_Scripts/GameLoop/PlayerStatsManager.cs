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
    private float _multiRocketChance;

    private readonly Dictionary<ResourceType, float> _doubleResourceChance = new();
    private readonly List<SpecialRocketSO> _unlockedSpecialRockets = new();

    public int MaxAmmo => _baseMaxAmmo + _bonusAmmo;
    public float RocketDamage => _baseRocketDamage + _bonusDamage;
    public float ExplosionRadius => _baseExplosionRadius + _bonusRadius;
    public float CritChance => Mathf.Clamp01(_baseCritChance + _bonusCritChance);
    public float CritMultiplier => _baseCritMultiplier;
    public float MultiRocketChance => Mathf.Clamp01(_multiRocketChance);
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

        CurrentAmmo--;
        GameEvents.RaiseAmmoChanged(CurrentAmmo);
        return true;
    }

    public void AddBonusAmmo(int amount) => _bonusAmmo += amount;
    public void AddBonusDamage(float amount) => _bonusDamage += amount;
    public void AddBonusRadius(float amount) => _bonusRadius += amount;
    public void AddBonusCritChance(float amount) => _bonusCritChance += amount;
    public void AddMultiRocketChance(float amount) => _multiRocketChance += amount;

    public void SetDoubleResourceChance(ResourceType type, float chance)
    {
        _doubleResourceChance[type] = Mathf.Clamp01(chance);
    }

    public float GetDoubleResourceChance(ResourceType type)
    {
        return _doubleResourceChance.TryGetValue(type, out float chance) ? chance : 0f;
    }

    public void UnlockSpecialRocket(SpecialRocketSO so)
    {
        if (!_unlockedSpecialRockets.Contains(so))
        {
            _unlockedSpecialRockets.Add(so);
        }
    }
}
