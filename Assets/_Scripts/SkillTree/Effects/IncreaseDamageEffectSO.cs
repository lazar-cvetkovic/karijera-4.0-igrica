using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Damage", fileName = "IncreaseDamageEffect")]
public class IncreaseDamageEffectSO : SkillEffectSO
{
    [FormerlySerializedAs("_damageIncrease")]
    [SerializeField] private float _damagePerRank = 1f;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddBonusDamage(_damagePerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusDamage(_damagePerRank);
    }

    public override string FormatPreview(int rank)
    {
        float total = _damagePerRank * Mathf.Max(0, rank);
        return $"Damage +{total:0.##}";
    }
}
