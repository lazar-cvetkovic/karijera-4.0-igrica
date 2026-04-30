using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Double Resource", fileName = "DoubleResourceEffect")]
public class DoubleResourceEffectSO : SkillEffectSO
{
    [SerializeField] private ResourceType _resourceType = ResourceType.Diamond;
    [FormerlySerializedAs("_doubleChance")]
    [SerializeField, Range(0f, 1f)] private float _chancePerRank = 0.05f;

    public override void ApplyRank(int rankApplied)
    {
        AddDelta(_chancePerRank);
    }

    public override void Apply()
    {
        AddDelta(_chancePerRank);
    }

    private void AddDelta(float delta)
    {
        float current = PlayerStatsManager.Instance.GetDoubleResourceChance(_resourceType);
        PlayerStatsManager.Instance.SetDoubleResourceChance(_resourceType, current + delta);
    }

    public override string FormatPreview(int rank)
    {
        float total = _chancePerRank * Mathf.Max(0, rank) * 100f;
        return $"Double {_resourceType} +{total:0.#}%";
    }
}
