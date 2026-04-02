using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Double Resource", fileName = "DoubleResourceEffect")]
public class DoubleResourceEffectSO : SkillEffectSO
{
    [SerializeField] private ResourceType _resourceType = ResourceType.Diamond;
    [SerializeField, Range(0f, 1f)] private float _doubleChance = 0.25f;

    public override void Apply()
    {
        float current = PlayerStatsManager.Instance.GetDoubleResourceChance(_resourceType);
        PlayerStatsManager.Instance.SetDoubleResourceChance(_resourceType, current + _doubleChance);
    }

    public override void Revert()
    {
        float current = PlayerStatsManager.Instance.GetDoubleResourceChance(_resourceType);
        PlayerStatsManager.Instance.SetDoubleResourceChance(_resourceType, current - _doubleChance);
    }
}
