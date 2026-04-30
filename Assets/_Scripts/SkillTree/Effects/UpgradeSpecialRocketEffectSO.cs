using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Upgrade Special Rocket", fileName = "UpgradeSpecialRocketEffect")]
public class UpgradeSpecialRocketEffectSO : SkillEffectSO
{
    [SerializeField] private SpecialRocketSO _rocketSo;
    [FormerlySerializedAs("_spawnChanceBonus")]
    [SerializeField, Range(0f, 1f)] private float _spawnChancePerRank = 0.05f;
    [FormerlySerializedAs("_damageMultiplierBonus")]
    [SerializeField] private float _damageMultiplierPerRank = 0.25f;

    public override void ApplyRank(int rankApplied)
    {
        if (_rocketSo == null) return;
        _rocketSo.UpgradeSpawnChance(_spawnChancePerRank);
        _rocketSo.UpgradeDamageMultiplier(_damageMultiplierPerRank);
    }

    public override void Apply()
    {
        ApplyRank(1);
    }

    public override string FormatPreview(int rank)
    {
        if (_rocketSo == null) return "Upgrade special rocket";
        float spawn = _spawnChancePerRank * Mathf.Max(0, rank) * 100f;
        float dmg = _damageMultiplierPerRank * Mathf.Max(0, rank);
        return $"{_rocketSo.DisplayName}: spawn +{spawn:0.#}%, damage ×{1f + dmg:0.##}";
    }
}
