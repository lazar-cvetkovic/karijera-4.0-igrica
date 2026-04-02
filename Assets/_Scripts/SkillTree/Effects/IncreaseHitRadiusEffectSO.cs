using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Hit Radius", fileName = "IncreaseHitRadiusEffect")]
public class IncreaseHitRadiusEffectSO : SkillEffectSO
{
    [SerializeField] private float _radiusIncrease = 0.5f;

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusRadius(_radiusIncrease);
    }

    public override void Revert()
    {
        PlayerStatsManager.Instance.AddBonusRadius(-_radiusIncrease);
    }
}
