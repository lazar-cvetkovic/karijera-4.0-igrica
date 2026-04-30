using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Hit Radius", fileName = "IncreaseHitRadiusEffect")]
public class IncreaseHitRadiusEffectSO : SkillEffectSO
{
    [FormerlySerializedAs("_radiusIncrease")]
    [SerializeField] private float _radiusPerRank = 0.5f;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddBonusRadius(_radiusPerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusRadius(_radiusPerRank);
    }

    public override string FormatPreview(int rank)
    {
        float total = _radiusPerRank * Mathf.Max(0, rank);
        return $"Explosion Radius +{total:0.##}";
    }
}
