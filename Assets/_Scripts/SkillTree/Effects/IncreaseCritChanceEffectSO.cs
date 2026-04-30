using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Crit Chance", fileName = "IncreaseCritChanceEffect")]
public class IncreaseCritChanceEffectSO : SkillEffectSO
{
    [FormerlySerializedAs("_critChanceIncrease")]
    [SerializeField, Range(0f, 1f)] private float _critChancePerRank = 0.05f;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddBonusCritChance(_critChancePerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusCritChance(_critChancePerRank);
    }

    public override string FormatPreview(int rank)
    {
        float total = _critChancePerRank * Mathf.Max(0, rank) * 100f;
        return $"Crit Chance +{total:0.#}%";
    }
}
