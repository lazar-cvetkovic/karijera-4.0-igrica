using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Crit Multiplier", fileName = "IncreaseCritMultiplierEffect")]
public class IncreaseCritMultiplierEffectSO : SkillEffectSO
{
    [SerializeField] private float _multiplierPerRank = 0.1f;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddBonusCritMultiplier(_multiplierPerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusCritMultiplier(_multiplierPerRank);
    }

    public override string FormatPreview(int rank)
    {
        float total = _multiplierPerRank * Mathf.Max(0, rank);
        return $"Crit Damage +{total:0.##}×";
    }
}
