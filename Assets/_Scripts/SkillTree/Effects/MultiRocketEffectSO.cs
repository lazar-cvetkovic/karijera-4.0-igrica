using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Multi Rocket", fileName = "MultiRocketEffect")]
public class MultiRocketEffectSO : SkillEffectSO
{
    [FormerlySerializedAs("_chanceIncrease")]
    [SerializeField, Range(0f, 1f)] private float _chancePerRank = 0.05f;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddMultiRocketChance(_chancePerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddMultiRocketChance(_chancePerRank);
    }

    public override string FormatPreview(int rank)
    {
        float total = _chancePerRank * Mathf.Max(0, rank) * 100f;
        return $"Multi-Rocket Chance +{total:0.#}%";
    }
}
