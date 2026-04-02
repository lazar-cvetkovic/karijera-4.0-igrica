using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Upgrade Special Rocket", fileName = "UpgradeSpecialRocketEffect")]
public class UpgradeSpecialRocketEffectSO : SkillEffectSO
{
    [SerializeField] private SpecialRocketSO _rocketSo;
    [SerializeField, Range(0f, 1f)] private float _spawnChanceBonus = 0.05f;
    [SerializeField] private float _damageMultiplierBonus = 0.25f;

    public override void Apply()
    {
        _rocketSo.UpgradeSpawnChance(_spawnChanceBonus);
        _rocketSo.UpgradeDamageMultiplier(_damageMultiplierBonus);
    }

    public override void Revert()
    {
        _rocketSo.UpgradeSpawnChance(-_spawnChanceBonus);
        _rocketSo.UpgradeDamageMultiplier(-_damageMultiplierBonus);
    }
}
