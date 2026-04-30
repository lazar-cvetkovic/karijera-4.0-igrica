using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Starting Bonus Resource", fileName = "StartingBonusResourceEffect")]
public class StartingBonusResourceEffectSO : SkillEffectSO
{
    [SerializeField] private ResourceType _resourceType = ResourceType.Silver;
    [SerializeField] private int _amountPerRank = 5;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddStartingResource(_resourceType, _amountPerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddStartingResource(_resourceType, _amountPerRank);
    }

    public override string FormatPreview(int rank)
    {
        int total = _amountPerRank * Mathf.Max(0, rank);
        return $"Start each run with +{total} {_resourceType}";
    }
}
